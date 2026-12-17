using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using KhaoJai.Contracts;

namespace KhaoJai.Api;

// One shared pilot allowance. Resolve any future account entitlements on the server only.
public sealed record Limits(int Calls, int Budget, int TranslationCost, int SpeechCost)
{
    public const int MaximumBudget = 10_000_000;
    public const int LessonReserve = 25_000;
}
public sealed record Reservation(Guid Id, string Device, DateTimeOffset Time, bool Speech, int Characters, int Cost,
    int AssessmentMs = 0, bool Lesson = false, int InputTokens = 0, int OutputTokens = 0);
public sealed record Decision(int Status, PilotUsage Usage, int Retry = 0);

// One small, bounded blob for the entire pilot. A conditional write commits replay protection,
// rolling limits and the spend reservation together, before any provider request.
public sealed class PilotLedger(BlobClient blob, TimeProvider clock,bool requireExisting = false)
{
    public static PilotLedger Create()
    {
        string? account = Environment.GetEnvironmentVariable("AzureWebJobsStorage__accountName");
        string? client = Environment.GetEnvironmentVariable("AzureWebJobsStorage__clientId");
        if (account is not {Length: >=3 and <=24} || !account.All(char.IsAsciiLetterOrDigit) || !Guid.TryParse(client,out _))
            throw new InvalidOperationException();
        var uri = new Uri($"https://{account}.blob.core.windows.net/pilot-quotas/reservations-v1.json");
        return new(new BlobClient(uri,new ManagedIdentityCredential(ManagedIdentityId.FromUserAssignedClientId(client)),
            new BlobClientOptions { Retry = { MaxRetries = 0 } }),TimeProvider.System,requireExisting:true);
    }

    private static PilotUsage Report(List<Reservation> rows, Limits limits, DateTimeOffset month) =>
        new(rows.Count, limits.Calls, rows.Count(x=>!x.Speech && !x.Lesson), rows.Where(x=>!x.Speech && !x.Lesson).Sum(x=>x.Characters),
            rows.Count(x=>x.Speech && x.AssessmentMs == 0), rows.Where(x=>x.Speech && x.AssessmentMs == 0).Sum(x=>x.Characters),
            rows.Sum(x=>x.Cost), limits.Budget, rows.Count(x=>x.AssessmentMs > 0),rows.Sum(x=>x.AssessmentMs),
            rows.Count(x=>x.Lesson),rows.Sum(x=>x.InputTokens),rows.Sum(x=>x.OutputTokens),
            rows.Where(x=>x.Lesson && x.InputTokens == 0).Sum(x=>x.Cost),month.AddMonths(1),Limits.LessonReserve);

    public Task<Decision> Check(string device, Submission? input, bool speech, Limits limits, CancellationToken ct,
        bool lesson = false) => Update(device,input,speech,limits,ct,lesson,null);

    public Task<Decision> Settle(string device,Submission input,Limits limits,TokenBill bill,CancellationToken ct) =>
        Update(device,input,false,limits,ct,true,bill);

    private async Task<Decision> Update(string device, Submission? input, bool speech, Limits limits,
        CancellationToken ct,bool lesson,TokenBill? bill)
    {
        if (limits.Budget is < 0 or > Limits.MaximumBudget || limits.TranslationCost < 0 || limits.SpeechCost < 0)
            throw new InvalidDataException();
        for (int attempt=0; attempt<10; attempt++)
        {
            List<Reservation> rows;
            var condition = new BlobRequestConditions();
            try
            {
                var data = (await blob.DownloadContentAsync(ct)).Value;
                rows = data.Content.ToObjectFromJson<List<Reservation>>() ?? throw new InvalidDataException();
                condition.IfMatch = data.Details.ETag;
            }
            catch (RequestFailedException ex) when (ex.ErrorCode == "BlobNotFound" && bill == null && !requireExisting)
            {
                rows = [];
                condition.IfNoneMatch = ETag.All;
            }
            var now = clock.GetUtcNow();
            var month = new DateTimeOffset(now.Year,now.Month,1,0,0,0,TimeSpan.Zero);
            // Keep the signature and rolling-rate windows across UTC month boundaries.
            if (rows.Any(r=>r.Cost < 0 || r.Time >= month.AddMonths(1))) throw new InvalidDataException();
            rows.RemoveAll(r=>r.Time < month && r.Time < now.AddMinutes(-4));
            PilotUsage ReportMonth() => Report(rows.Where(r=>r.Time >= month).ToList(),limits,month);
            var usage = ReportMonth();
            if (input == null) return new(200,usage);
            if (bill != null)
            {
                int index = rows.FindIndex(r=>r.Id == input.Id && r.Lesson && r.Device == device);
                if (index < 0 || rows[index].InputTokens != 0 || bill.MicroUsd > rows[index].Cost)
                    throw new InvalidDataException();
                rows[index] = rows[index] with { InputTokens = bill.Input, OutputTokens = bill.Output, Cost = bill.MicroUsd };
            }
            else
            {
                if (rows.Any(x=>x.Id == input.Id)) return new(409,usage);
                int cost = lesson ? Limits.LessonReserve : speech ? limits.SpeechCost : limits.TranslationCost;
                if (usage.Calls >= limits.Calls || cost > limits.Budget - usage.ReservedMicroUsd)
                    return new(429,usage);
                var recent = rows.Where(x=>x.Time > now.AddMinutes(-1)).ToList();
                var mine = recent.Where(x=>x.Device == device).ToList();
                if (mine.Count >= 5 || recent.Count >= 15)
                {
                    var oldest = (mine.Count >= 5 ? mine : recent).Min(x=>x.Time);
                    return new(429,usage,Math.Clamp((int)Math.Ceiling((oldest.AddMinutes(1)-now).TotalSeconds),1,60));
                }
                int chars = input.Text.EnumerateRunes().Count() + (input.Words?.Sum(w=>w.EnumerateRunes().Count()) ?? 0);
                rows.Add(new(input.Id,device,now,speech,chars,cost, (input.Pcm?.Length ?? 0)/32,lesson));
            }
            try
            {
                await blob.UploadAsync(BinaryData.FromObjectAsJson(rows),new BlobUploadOptions { Conditions = condition },ct);
                return new(200,ReportMonth());
            }
            catch (RequestFailedException ex) when (ex.Status == 412 || ex.ErrorCode == "BlobAlreadyExists")
            {
                await Task.Delay(Random.Shared.Next(8,45),ct);
            }
        }
        throw new TimeoutException();
    }
}
