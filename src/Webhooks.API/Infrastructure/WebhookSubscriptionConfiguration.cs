using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Webhooks.API.Infrastructure;

internal sealed class WebhookSubscriptionConfiguration : IEntityTypeConfiguration<WebhookSubscription>
{
    public void Configure(EntityTypeBuilder<WebhookSubscription> eb)
    {
        eb.ToTable("Subscriptions", "webhooks");

        eb.HasIndex(s => s.UserId);
        eb.HasIndex(s => s.Type);
    }
}
