using DocumentScanner.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocumentScanner.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<JobApplication> Applications => Set<JobApplication>();
}
