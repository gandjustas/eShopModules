namespace Webhooks.API.Infrastructure;

internal static class WebhooksContextExtensions
{
    extension(DbContext context)
    {
        public DbSet<WebhookSubscription> Subscriptions => context.Set<WebhookSubscription>();
    }
}
