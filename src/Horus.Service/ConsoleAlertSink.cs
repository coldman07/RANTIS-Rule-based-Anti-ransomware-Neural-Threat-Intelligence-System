using Horus.Application;
using Horus.Domain;

namespace Horus.Service;

internal sealed class ConsoleAlertSink : IAlertSink
{
    public ValueTask PublishAsync(RansomwareAlert alert, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Console.WriteLine();
        Console.WriteLine("HORUS ALERT — suspicious canary activity detected");
        Console.WriteLine($"Time:       {alert.DetectedAt:O}");
        Console.WriteLine($"Canary ID:  {alert.CanaryId}");
        Console.WriteLine($"Action:     {alert.AccessKind}");
        Console.WriteLine($"Confidence: {alert.Confidence}");
        Console.WriteLine($"Source:     {alert.EvidenceSource}");
        Console.WriteLine($"Process ID: {alert.ProcessId?.ToString() ?? "unavailable from this event source"}");
        Console.WriteLine($"Process:    {alert.ProcessPath ?? "unavailable from this event source"}");
        Console.WriteLine($"Details:    {alert.Explanation}");
        Console.WriteLine("Response:   observe-only; no process or network action was taken");

        return ValueTask.CompletedTask;
    }
}
