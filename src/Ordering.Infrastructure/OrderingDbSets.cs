namespace eShop.Ordering.Infrastructure;

/// <summary>The ordering sets of the host's DbContext, which knows its entities from the modules' configurations.</summary>
public static class OrderingDbSets
{
    extension(DbContext context)
    {
        public DbSet<Order> Orders => context.Set<Order>();
        public DbSet<OrderItem> OrderItems => context.Set<OrderItem>();
        public DbSet<PaymentMethod> Payments => context.Set<PaymentMethod>();
        public DbSet<Buyer> Buyers => context.Set<Buyer>();
        public DbSet<CardType> CardTypes => context.Set<CardType>();
    }
}
