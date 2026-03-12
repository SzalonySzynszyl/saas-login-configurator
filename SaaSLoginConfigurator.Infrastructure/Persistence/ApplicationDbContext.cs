using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SaaSLoginConfigurator.Domain.Entities;
using SaaSLoginConfigurator.Infrastructure.Identity;

namespace SaaSLoginConfigurator.Infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<GlobalLoginPolicy> GlobalLoginPolicies => Set<GlobalLoginPolicy>();
    public DbSet<TenantLoginSettings> TenantLoginSettings => Set<TenantLoginSettings>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Tenant>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        builder.Entity<GlobalLoginPolicy>(e =>
        {
            e.HasKey(x => x.Id);
        });

        builder.Entity<TenantLoginSettings>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.TenantId).IsUnique();
        });
    }
}