var builder = DistributedApplication.CreateBuilder(args);

var storage = builder.AddAzureStorage("storage").RunAsEmulator();

builder.AddAzureFunctionsProject<Projects.KhaoJai_Api>("api")
    .WithHostStorage(storage)
    .WaitFor(storage)
    .WithHttpHealthCheck("/api/health");

// Only named pipeline steps can change the pilot. Local F5 still uses Azurite.
#pragma warning disable ASPIREPIPELINES001 // Explicit opt-in to named steps on pinned Aspire 13.6.5
foreach (var mode in new[] { "check", "deploy", "code", "verify" })
{
    builder.Pipeline.AddStep($"pilot-{mode}", async context =>
    {
        var start = new System.Diagnostics.ProcessStartInfo("pwsh") { UseShellExecute = false };
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-File");
        start.ArgumentList.Add(Path.Combine(builder.AppHostDirectory, "azure", "pilot.ps1"));
        start.ArgumentList.Add(mode);
        context.CancellationToken.ThrowIfCancellationRequested();
        using var process = System.Diagnostics.Process.Start(start)
            ?? throw new InvalidOperationException("PowerShell 7 is required.");
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Pilot {mode} failed with exit code {process.ExitCode}.");
    });
}

#pragma warning restore ASPIREPIPELINES001
builder.Build().Run();
