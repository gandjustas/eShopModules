namespace eShop.Ordering.Infrastructure;

public static class OrderingContextExtensions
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
