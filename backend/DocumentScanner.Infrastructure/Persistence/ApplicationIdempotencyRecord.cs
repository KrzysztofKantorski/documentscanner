using DocumentScanner.Domain.Entities;

namespace DocumentScanner.Infrastructure.Persistence;

public sealed class ApplicationIdempotencyRecord
{
    public required string Key { get; init; }
    public Guid ApplicationId { get; init; }
    public required DateTimeOffset CreatedAtUtc { get; init; }
    public required DateTimeOffset ExpiresAtUtc { get; init; }
    public JobApplication Application { get; init; } = null!;
}
