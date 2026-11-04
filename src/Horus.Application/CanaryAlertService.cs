using Horus.Domain;

namespace Horus.Application;

public sealed class CanaryAlertService(ICanaryEventSource eventSource, IAlertSink alertSink)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var access = await eventSource.ReadNextAsync(cancellationToken).ConfigureAwait(false);
            if (access is null)
            {
                continue;
            }

            var alert = new RansomwareAlert(
                Guid.NewGuid(),
                access.CanaryId,
                access.ObservedAt,
                access.Kind,
                GetConfidence(access.Kind, access.ProcessId),
                access.Source,
                access.ProcessId,
                access.ProcessPath,
                BuildExplanation(access));

            await alertSink.PublishAsync(alert, cancellationToken).ConfigureAwait(false);
        }
    }

    private static AlertConfidence GetConfidence(CanaryAccessKind kind, int? processId)
    {
        if (kind is CanaryAccessKind.Write or CanaryAccessKind.Rename or CanaryAccessKind.Delete)
        {
            return processId.HasValue ? AlertConfidence.High : AlertConfidence.Medium;
        }

        return kind == CanaryAccessKind.Read ? AlertConfidence.Low : AlertConfidence.Unknown;
    }

    private static string BuildExplanation(CanaryAccess access)
    {
        var action = access.Kind switch
        {
            CanaryAccessKind.Read => "read",
            CanaryAccessKind.Write => "modified",
            CanaryAccessKind.Rename => "renamed",
            CanaryAccessKind.Delete => "deleted",
            _ => "accessed"
        };

        return $"A monitored canary was {action}. This is suspicious activity, not proof of ransomware.";
    }
}
