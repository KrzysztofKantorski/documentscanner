using DocumentScanner.Domain.Entities;

namespace DocumentScanner.Application.Applications
{
    public interface IApplicationRepository
    {
        Task<Guid?> FindApplicationIdByIdempotencyKeyAsync(
            string key,
            CancellationToken cancellationToken);

        Task<Guid> SaveAsync(
            JobApplication application,
            string? idempotencyKey,
            CancellationToken cancellationToken);
    }
}