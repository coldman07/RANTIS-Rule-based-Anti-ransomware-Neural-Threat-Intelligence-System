using Horus.Domain;

namespace Horus.Application;

public interface IAlertSink
{
    ValueTask PublishAsync(RansomwareAlert alert, CancellationToken cancellationToken);
}
