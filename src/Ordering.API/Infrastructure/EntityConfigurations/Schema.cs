namespace eShop.Ordering.API.Infrastructure.EntityConfigurations;

// Ordering tables live in their own schema of the database shared by the modules of the host
internal static class Schema
{
    public const string Ordering = "ordering";
}
