using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Webhooks.API.Infrastructure;

internal sealed class WebhookDeliveryConfiguration : IEntityTypeConfiguration<WebhookDelivery>
{
    public void Configure(EntityTypeBuilder<WebhookDelivery> eb)
    {
        eb.ToTable("Deliveries", "webhooks");

        // The worker looks for what is pending and due
        eb.HasIndex(d => new { d.Status, d.NextAttemptAt });
    }
}
