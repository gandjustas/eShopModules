using FusionModules;
using FusionModules.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace eShop.WebApp.Data;

// dotnet ef builds the model outside the host, so the modules are named here: KnownModules is generated from
// the references of this project
internal sealed class ShopContextFactory : IDesignTimeDbContextFactory<ShopContext>
{
    public ShopContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ShopContext>()
            .UseNpgsql("Host=localhost;Database=shopdb", npgsql => npgsql.UseVector())
            .UseModules(KnownModules.Names)
            .Options;

        return new ShopContext(options);
    }
}
