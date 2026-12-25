namespace Webhooks.API.Infrastructure;

/// <remarks>
/// Add migrations using the following command inside the 'Webhooks.API' project directory:
///
/// dotnet ef migrations add [migration-name]
/// </remarks>
internal class WebhooksContext(DbContextOptions<WebhooksContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new WebhookSubscriptionConfiguration());
    }
}
