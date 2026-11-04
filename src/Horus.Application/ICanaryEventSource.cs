using Horus.Domain;

namespace Horus.Application;

public interface ICanaryEventSource
{
    string PlatformName { get; }

    ValueTask<CanaryAccess?> ReadNextAsync(CancellationToken cancellationToken);
}
