using DocumentScanner.Application.Applications;
using DocumentScanner.Domain.Entities;

namespace DocumentScanner.Infrastructure.Persistence;

public sealed class PostgresApplicationRepository(ApplicationDbContext db)
    : IApplicationRepository
{
    public async Task SaveAsync(JobApplication application, CancellationToken cancellationToken)
    {
        db.Applications.Add(application);
        await db.SaveChangesAsync(cancellationToken);
    }
}
