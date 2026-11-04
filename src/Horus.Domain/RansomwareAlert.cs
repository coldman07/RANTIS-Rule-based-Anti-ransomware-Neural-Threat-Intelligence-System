namespace Horus.Domain;

public enum AlertConfidence
{
    Unknown = 0,
    Low = 1,
    Medium = 2,
    High = 3
}

public sealed record RansomwareAlert(
    Guid Id,
    Guid CanaryId,
    DateTimeOffset DetectedAt,
    CanaryAccessKind AccessKind,
    AlertConfidence Confidence,
    string EvidenceSource,
    int? ProcessId,
    string? ProcessPath,
    string Explanation);
