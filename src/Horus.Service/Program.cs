using System.Runtime.InteropServices;
using Horus.Application;
using Horus.Service;

if (args.Length < 2 || !string.Equals(args[0], "monitor", StringComparison.OrdinalIgnoreCase))
{
    Console.WriteLine("HORUS ransomware canary monitor (observe-only)");
    Console.WriteLine($"Host platform: {RuntimeInformation.OSDescription}");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run --project src/Horus.Service -- monitor <canary-file> [<canary-file> ...]");
    Console.WriteLine();
    Console.WriteLine("This prototype observes changes to existing files only. It does not enroll canaries,");
    Console.WriteLine("identify the process responsible, or take mitigation actions.");
    return args.Length == 0 ? 0 : 2;
}

try
{
    using var cancellationSource = new CancellationTokenSource();
    Console.CancelKeyPress += (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellationSource.Cancel();
    };

    using var eventSource = new FileSystemCanaryEventSource(args.Skip(1));
    var alertService = new CanaryAlertService(eventSource, new ConsoleAlertSink());

    Console.WriteLine("HORUS ransomware canary monitor");
    Console.WriteLine($"Platform: {eventSource.PlatformName}");
    Console.WriteLine($"Canaries: {args.Length - 1}");
    Console.WriteLine("Mode: observe-only — press Ctrl+C to stop");
    Console.WriteLine("Notice: filesystem notifications do not identify the process that changed a file.");

    try
    {
        await alertService.RunAsync(cancellationSource.Token);
    }
    catch (OperationCanceledException) when (cancellationSource.IsCancellationRequested)
    {
        Console.WriteLine("Stopping monitor. No mitigation actions were taken.");
    }
}
catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Unable to start canary monitoring: {exception.Message}");
    return 1;
}

return 0;
