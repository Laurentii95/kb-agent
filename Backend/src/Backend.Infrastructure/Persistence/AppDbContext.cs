using Backend.Application.Common.Abstractions;
using Backend.Domain.Audit;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Queue;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Persistence;

/// <summary>The EF Core context of the application database, with every tenant-owned entity filtered by the active tenant.</summary>
public sealed class AppDbContext : DbContext, IAppDbContext, IDataProtectionKeyContext
{
    private readonly ICurrentUser _currentUser;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<Membership> Memberships => Set<Membership>();

    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<QueuedJob> Jobs => Set<QueuedJob>();

    private Guid? ActiveTenantId => _currentUser.TenantId;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSnakeCaseNamingConvention().AddInterceptors(new TenantSessionInterceptor(_currentUser));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<Tenant>().HasQueryFilter(tenant => tenant.Id == ActiveTenantId);
        modelBuilder.Entity<Membership>().HasQueryFilter(membership => membership.TenantId == ActiveTenantId);
        modelBuilder.Entity<AuditEvent>().HasQueryFilter(auditEvent => auditEvent.TenantId == ActiveTenantId);
    }
}
