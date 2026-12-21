using DocumentScanner.Domain.Entities;
using DocumentScanner.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DocumentScanner.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<AppUser>(options)
{
    public DbSet<JobApplication> Applications => Set<JobApplication>();
    public DbSet<ApplicationIdempotencyRecord> IdempotencyRecords => Set<ApplicationIdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationIdempotencyRecord>(entity =>
        {
            entity.ToTable("ApplicationIdempotencyRecords");
            entity.HasKey(record => record.Key)
                .HasName(PostgresApplicationRepository.IdempotencyKeyConstraintName);
            entity.HasIndex(record => record.ExpiresAtUtc);
            entity.HasOne(record => record.Application)
                .WithOne()
                .HasForeignKey<ApplicationIdempotencyRecord>(record => record.ApplicationId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
