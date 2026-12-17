using System.Text.Json;
using KhaoJai.Contracts.V1;
using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;

namespace KhaoJai.Tests;

public class FoundationTests
{
    [Fact]
    public void HealthMatchesFunctionsWireFormat() =>
        Assert.Equal("""{"status":"healthy"}""", JsonSerializer.Serialize(new HealthResponse("healthy")));

    [Fact]
    public void DraftPreservesGroupsAndToneSequence()
    {
        Assert.Equal(4, Lesson.Words.Count);
        Assert.Equal(Lesson.Thai, string.Concat(Lesson.Words.Select(w => w.Thai)));
        Assert.Equal("Falling · High · Mid · Rising · High", string.Join(" · ", Lesson.Words.Select(w => w.Tones)));
    }

    [Theory]
    [InlineData(" where are you going tomorrow ", CaptureMode.Say, true)]
    [InlineData(Lesson.Thai, CaptureMode.Listen, true)]
    [InlineData(Lesson.Thai, CaptureMode.Say, false)]
    [InlineData("ไปไหน", CaptureMode.Listen, false)]
    [InlineData("", CaptureMode.Say, false)]
    public void OnlySupportedInputMatches(string input, CaptureMode mode, bool expected) =>
        Assert.Equal(expected, Lesson.Matches(input, mode));

    [Theory]
    [InlineData("listen", CaptureMode.Listen)]
    [InlineData("say", CaptureMode.Say)]
    public void NavigationIsSingleUse(string action, CaptureMode expected)
    {
        var router = new CaptureRouter();
        var now = DateTimeOffset.UtcNow;
        var request = new Capture(action, Guid.NewGuid(), now);
        Assert.Equal(expected, router.Consume(request, now));
        Assert.Null(router.Consume(request, now));
    }

    [Theory]
    [InlineData("khaojai://say", "say")]
    [InlineData("khaojai://listen", "listen")]
    [InlineData("khaojai://listen?record=true", null)]
    [InlineData("khaojai://say/secret", null)]
    [InlineData("https://listen", null)]
    public void OnlyExactWidgetLinksAreAccepted(string url, string? action) =>
        Assert.Equal(action, CaptureRouter.WidgetAction(url));

    [Theory]
    [InlineData("say", -10)]
    [InlineData("listen", 1)]
    [InlineData("listen?record=true", 0)]
    [InlineData("record", 0)]
    public void RejectsInvalidRequest(string action, int offset)
    {
        var now = DateTimeOffset.UtcNow;
        Assert.Null(new CaptureRouter().Consume(new(action, Guid.NewGuid(), now.AddSeconds(offset)), now));
    }

    [Fact]
    public async Task OnlyExplicitPublicSelectionSurvivesReopen()
    {
        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            var store = new SqliteShortlist(path);
            Assert.False(await store.ContainsAsync(Lesson.Id, default));
            await Assert.ThrowsAsync<ArgumentException>(() => store.SetAsync("private input", true, default));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.SetAsync(Lesson.Id, true, new(true)));
            Assert.False(await store.ContainsAsync(Lesson.Id, default));
            await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => store.SetAsync(Lesson.Id, true, default)));
            var reopened = new SqliteShortlist(path);
            Assert.True(await reopened.ContainsAsync(Lesson.Id, default));
            await reopened.SetAsync(Lesson.Id, false, default);
            Assert.False(await store.ContainsAsync(Lesson.Id, default));
            using var db = new SqliteConnection($"Data Source={path};Pooling=False");
            db.Open();
            using var command = db.CreateCommand();
            command.CommandText = "PRAGMA user_version=2";
            command.ExecuteNonQuery();
            await Assert.ThrowsAsync<InvalidDataException>(() => store.SetAsync(Lesson.Id, true, default));
        }
        finally { File.Delete(path); }
    }
}

