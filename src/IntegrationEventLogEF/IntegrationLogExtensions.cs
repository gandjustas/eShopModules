using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace eShop.IntegrationEventLogEF;

public static class IntegrationLogExtensions
{
    /// <summary>The schema of the outbox table shared by the modules of one host.</summary>
    public const string Schema = "eventlog";

    public static void UseIntegrationEventLogs(this ModelBuilder builder)
        => builder.ApplyConfiguration(new IntegrationEventLogEntryConfiguration());
}

public sealed class IntegrationEventLogEntryConfiguration : IEntityTypeConfiguration<IntegrationEventLogEntry>
{
    public void Configure(EntityTypeBuilder<IntegrationEventLogEntry> builder)
    {
        builder.ToTable("IntegrationEventLog", IntegrationLogExtensions.Schema);

        builder.HasKey(e => e.EventId);
    }
}
