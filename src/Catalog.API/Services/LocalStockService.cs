using eShop.Contracts.Catalog;

namespace eShop.Catalog.API.Services;

// The stock for the orders in the same process. It uses the DbContext of the caller's scope, so what it takes out of
// the stock is saved and committed, or rolled back, with the order
internal sealed class LocalStockService(DbContext context) : IStockService
{
    public async Task<IReadOnlyCollection<int>> FindMissingAsync(IReadOnlyCollection<StockItem> items)
    {
        var missing = new List<int>();

        foreach (var item in items)
        {
            // Read from the database, not from what the context has tracked; a product that is not there is not missing
            var stock = await context.CatalogItems.AsNoTracking()
                .Where(catalogItem => catalogItem.Id == item.ProductId)
                .Select(catalogItem => (int?)catalogItem.AvailableStock)
                .SingleOrDefaultAsync();

            if (stock < item.Units)
            {
                missing.Add(item.ProductId);
            }
        }

        return missing;
    }

    /// <summary>
    /// Takes the units out of the stock in one statement that holds the row until the transaction ends, so two orders
    /// for the last units cannot both get them: the one that comes second finds too little and fails, and its command
    /// is rolled back with what the first items of it took.
    /// </summary>
    public async Task TakeAsync(IReadOnlyCollection<StockItem> items)
    {
        foreach (var item in items)
        {
            var taken = await context.CatalogItems
                .Where(catalogItem => catalogItem.Id == item.ProductId && catalogItem.AvailableStock >= item.Units)
                .ExecuteUpdateAsync(set => set.SetProperty(catalogItem => catalogItem.AvailableStock, catalogItem => catalogItem.AvailableStock - item.Units));

            if (taken == 0 && await context.CatalogItems.AnyAsync(catalogItem => catalogItem.Id == item.ProductId))
            {
                throw new NotEnoughStockException(item.ProductId, item.Units);
            }
        }
    }

    public async Task ReturnAsync(IReadOnlyCollection<StockItem> items)
    {
        foreach (var item in items)
        {
            await context.CatalogItems
                .Where(catalogItem => catalogItem.Id == item.ProductId)
                .ExecuteUpdateAsync(set => set.SetProperty(catalogItem => catalogItem.AvailableStock, catalogItem => catalogItem.AvailableStock + item.Units));
        }
    }
}
