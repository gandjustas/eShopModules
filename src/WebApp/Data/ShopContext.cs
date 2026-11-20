using eShop.IntegrationEventLogEF;
using FusionModules.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace eShop.WebApp.Data;

/// <remarks>
/// The one DbContext of the host. Its model is composed from the entity configurations of the modules the host
/// loads, each module keeps its tables in a schema of its own. It is an IdentityDbContext, which describes the tables
/// of ASP.NET Identity, the Identity module only moves them into its schema. Add migrations using the following command
/// inside the 'WebApp' project directory:
///
/// dotnet ef migrations add [migration-name]
/// </remarks>
internal sealed class ShopContext(DbContextOptions<ShopContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    private const string IdentitySchema = "identity";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // The tables of ASP.NET Identity come from the base class
        base.OnModelCreating(modelBuilder);

        // Vector search of the catalog
        modelBuilder.HasPostgresExtension("vector");

        // The outbox is shared by the modules that publish integration events
        modelBuilder.UseIntegrationEventLogs();

        modelBuilder.ApplyModuleConfigurations(this);

        // ... and live in the schema of the Identity module
        modelBuilder.Entity<ApplicationUser>().ToTable("AspNetUsers", IdentitySchema);
        modelBuilder.Entity<IdentityRole>().ToTable("AspNetRoles", IdentitySchema);
        modelBuilder.Entity<IdentityUserClaim<string>>().ToTable("AspNetUserClaims", IdentitySchema);
        modelBuilder.Entity<IdentityUserLogin<string>>().ToTable("AspNetUserLogins", IdentitySchema);
        modelBuilder.Entity<IdentityUserToken<string>>().ToTable("AspNetUserTokens", IdentitySchema);
        modelBuilder.Entity<IdentityUserRole<string>>().ToTable("AspNetUserRoles", IdentitySchema);
        modelBuilder.Entity<IdentityRoleClaim<string>>().ToTable("AspNetRoleClaims", IdentitySchema);
    }
}
