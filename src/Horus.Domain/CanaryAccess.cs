namespace Horus.Domain;

public enum CanaryAccessKind
{
    Unknown = 0,
    Read = 1,
    Write = 2,
    Rename = 3,
    Delete = 4
}

public sealed record CanaryAccess
{
    public CanaryAccess(
        Guid canaryId,
        string path,
        CanaryAccessKind kind,
        DateTimeOffset observedAt,
        string source,
        int? processId = null,
        string? processPath = null)
    {
        if (canaryId == Guid.Empty)
        {
            throw new ArgumentException("An access event must identify its canary.", nameof(canaryId));
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("An access event must include the observed path.", nameof(path));
        }

        if (string.IsNullOrWhiteSpace(source))
        {
            throw new ArgumentException("An access event must identify its source.", nameof(source));
        }

        if (processId is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(processId), "A process ID must be positive when provided.");
        }

        CanaryId = canaryId;
        Path = path;
        Kind = kind;
        ObservedAt = observedAt;
        Source = source;
        ProcessId = processId;
        ProcessPath = processPath;
    }

    public Guid CanaryId { get; }

    public string Path { get; }

    public CanaryAccessKind Kind { get; }

    public DateTimeOffset ObservedAt { get; }

    public string Source { get; }

    public int? ProcessId { get; }

    public string? ProcessPath { get; }
}
