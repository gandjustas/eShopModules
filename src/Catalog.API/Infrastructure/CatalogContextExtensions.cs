namespace eShop.Catalog.API.Infrastructure;

internal static class CatalogContextExtensions
{
    extension(DbContext context)
    {
        public DbSet<CatalogItem> CatalogItems => context.Set<CatalogItem>();
        public DbSet<CatalogBrand> CatalogBrands => context.Set<CatalogBrand>();
        public DbSet<CatalogType> CatalogTypes => context.Set<CatalogType>();
    }
}
