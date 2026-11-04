using System.Collections.Concurrent;
using System.Threading.Channels;
using Horus.Domain;

namespace Horus.Application;

/// <summary>
/// Observes filesystem notifications for explicitly registered canary files.
/// Filesystem notifications do not identify the process that caused the change.
/// </summary>
public sealed class FileSystemCanaryEventSource : ICanaryEventSource, IDisposable
{
    private readonly Channel<CanaryAccess> _events = Channel.CreateBounded<CanaryAccess>(
        new BoundedChannelOptions(1024)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

    private readonly Dictionary<string, Canary> _canariesByPath;
    private readonly FileSystemWatcher[] _watchers;
    private long _droppedEventCount;
    private bool _disposed;

    public FileSystemCanaryEventSource(IEnumerable<string> canaryPaths)
    {
        ArgumentNullException.ThrowIfNull(canaryPaths);

        var pathComparer = OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;
        _canariesByPath = new Dictionary<string, Canary>(pathComparer);

        foreach (var rawPath in canaryPaths)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                throw new ArgumentException("Canary paths cannot be empty.", nameof(canaryPaths));
            }

            var path = Path.GetFullPath(rawPath);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The registered canary file must already exist.", path);
            }

            if (!_canariesByPath.ContainsKey(path))
            {
                _canariesByPath.Add(path, new Canary(Guid.NewGuid(), path, DateTimeOffset.UtcNow));
            }
        }

        if (_canariesByPath.Count == 0)
        {
            throw new ArgumentException("At least one canary path is required.", nameof(canaryPaths));
        }

        _watchers = _canariesByPath.Keys
            .Select(Path.GetDirectoryName)
            .Where(directory => directory is not null)
            .Distinct(pathComparer)
            .Select(CreateWatcher)
            .ToArray();

        foreach (var watcher in _watchers)
        {
            watcher.EnableRaisingEvents = true;
        }
    }

    public string PlatformName => OperatingSystem.IsWindows()
        ? "Windows filesystem notifications"
        : OperatingSystem.IsLinux()
            ? "Linux filesystem notifications"
            : "Cross-platform filesystem notifications";

    public long DroppedEventCount => Interlocked.Read(ref _droppedEventCount);

    public async ValueTask<CanaryAccess?> ReadNextAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (Interlocked.Exchange(ref _droppedEventCount, 0) > 0)
        {
            var canary = _canariesByPath.Values.First();
            return CreateAccess(canary, CanaryAccessKind.Unknown, "filesystem-notification-overflow");
        }

        return await _events.Reader.ReadAsync(cancellationToken).ConfigureAwait(false);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var watcher in _watchers)
        {
            watcher.Dispose();
        }

        _events.Writer.TryComplete();
    }

    private FileSystemWatcher CreateWatcher(string? directory)
    {
        if (directory is null)
        {
            throw new InvalidOperationException("Canary path has no parent directory.");
        }

        var watcher = new FileSystemWatcher(directory)
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
            InternalBufferSize = 16 * 1024,
            EnableRaisingEvents = false
        };

        watcher.Changed += (_, args) => Publish(args.FullPath, CanaryAccessKind.Write);
        watcher.Created += (_, args) => Publish(args.FullPath, CanaryAccessKind.Write);
        watcher.Deleted += (_, args) => Publish(args.FullPath, CanaryAccessKind.Delete);
        watcher.Renamed += (_, args) =>
        {
            Publish(args.OldFullPath, CanaryAccessKind.Rename);
            Publish(args.FullPath, CanaryAccessKind.Rename);
        };
        watcher.Error += (_, _) => PublishWatcherFailure();
        return watcher;
    }

    private void Publish(string changedPath, CanaryAccessKind kind)
    {
        var normalizedPath = Path.GetFullPath(changedPath);
        if (_canariesByPath.TryGetValue(normalizedPath, out var canary))
        {
            TryPublish(CreateAccess(canary, kind, "filesystem-notification"));
        }
    }

    private void PublishWatcherFailure()
    {
        foreach (var canary in _canariesByPath.Values)
        {
            TryPublish(CreateAccess(canary, CanaryAccessKind.Unknown, "filesystem-watcher-error"));
        }
    }

    private void TryPublish(CanaryAccess access)
    {
        if (!_events.Writer.TryWrite(access))
        {
            Interlocked.Increment(ref _droppedEventCount);
        }
    }

    private static CanaryAccess CreateAccess(Canary canary, CanaryAccessKind kind, string source) =>
        new(canary.Id, canary.Path, kind, DateTimeOffset.UtcNow, source);
}
