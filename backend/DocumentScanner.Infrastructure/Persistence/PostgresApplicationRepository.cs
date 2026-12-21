using DocumentScanner.Application.Applications;
using DocumentScanner.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DocumentScanner.Infrastructure.Persistence;

public sealed class PostgresApplicationRepository(ApplicationDbContext db)
    : IApplicationRepository
{
    public const string IdempotencyKeyConstraintName = "PK_ApplicationIdempotencyRecords";

    private static readonly TimeSpan IdempotencyKeyLifetime = TimeSpan.FromHours(24);

    public Task<Guid?> FindApplicationIdByIdempotencyKeyAsync(
        string key,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        return db.IdempotencyRecords
            .Where(record => record.Key == key && record.ExpiresAtUtc > now)
            .Select(record => (Guid?)record.ApplicationId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid> SaveAsync(
        JobApplication application,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            await db.IdempotencyRecords
                .Where(record => record.ExpiresAtUtc <= now)
                .ExecuteDeleteAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(idempotencyKey))
            {
                var existingApplicationId = await db.IdempotencyRecords
                    .Where(record => record.Key == idempotencyKey)
                    .Select(record => (Guid?)record.ApplicationId)
                    .SingleOrDefaultAsync(cancellationToken);

                if (existingApplicationId is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return existingApplicationId.Value;
                }
            }

            db.Applications.Add(application);

            if (!string.IsNullOrWhiteSpace(idempotencyKey))
            {
                db.IdempotencyRecords.Add(new ApplicationIdempotencyRecord
                {
                    Key = idempotencyKey,
                    ApplicationId = application.Id,
                    CreatedAtUtc = now,
                    ExpiresAtUtc = now.Add(IdempotencyKeyLifetime),
                    Application = application
                });
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return application.Id;
        }
        catch (DbUpdateException exception) when (
            !string.IsNullOrWhiteSpace(idempotencyKey) &&
            IsIdempotencyKeyConflict(exception))
        {
            db.ChangeTracker.Clear();

            var existingApplicationId = await FindApplicationIdByIdempotencyKeyAsync(
                idempotencyKey,
                cancellationToken);

            if (existingApplicationId is not null)
            {
                return existingApplicationId.Value;
            }

            throw;
        }
    }

    private static bool IsIdempotencyKeyConflict(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: IdempotencyKeyConstraintName
        };
    }
}
