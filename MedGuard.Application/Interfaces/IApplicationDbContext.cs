using Microsoft.EntityFrameworkCore;
using MedGuard.Domain.Entities;

namespace MedGuard.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<ClinicalCase> ClinicalCases { get; }
    DbSet<AuditLog> AuditLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
