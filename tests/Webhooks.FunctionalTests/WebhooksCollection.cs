namespace eShop.Webhooks.FunctionalTests;

/// <summary>The two classes of tests share the host and the PostgreSQL container, which is slow to start. They run one after the other.</summary>
[CollectionDefinition(Name)]
public sealed class WebhooksCollection : ICollectionFixture<WebhooksApiFixture>
{
    public const string Name = "webhooks";
}
