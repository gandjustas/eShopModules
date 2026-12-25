namespace Webhooks.API.Infrastructure;

public static class WebhooksContextExtensions
{
    extension(DbContext context)
    {
        public DbSet<WebhookSubscription> Subscriptions => context.Set<WebhookSubscription>();
    }
}
