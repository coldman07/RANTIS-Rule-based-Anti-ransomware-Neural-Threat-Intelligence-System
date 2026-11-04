namespace Horus.Domain;

public sealed record Canary
{
    public Canary(Guid id, string path, DateTimeOffset enrolledAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A canary must have a non-empty identifier.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("A canary path is required.", nameof(path));
        }

        Id = id;
        Path = path;
        EnrolledAt = enrolledAt;
    }

    public Guid Id { get; }

    public string Path { get; }

    public DateTimeOffset EnrolledAt { get; }
}
