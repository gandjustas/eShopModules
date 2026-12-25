using eShop.AppHost;
using eShop.Mobile;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddForwardedHeaders();
builder.AddAzureContainerAppEnvironment("aca");

var redis = builder.AddRedis("redis");
var rabbitMq = builder.AddRabbitMQ("eventbus")
    .WithLifetime(ContainerLifetime.Persistent);
var postgres = builder.AddPostgres("postgres")
    .WithImage("ankane/pgvector")
    .WithImageTag("latest")
    .WithLifetime(ContainerLifetime.Persistent);

var catalogDb = postgres.AddDatabase("catalogdb");
var identityDb = postgres.AddDatabase("identitydb");
var orderDb = postgres.AddDatabase("orderingdb");
var webhooksDb = postgres.AddDatabase("webhooksdb");

var launchProfileName = ShouldUseHttpForEndpoints() ? "http" : "https";

// Services
var webApp = builder.AddDotnetProject("webapp", "../WebApp", o => o.LaunchProfileName = launchProfileName);

var identityEndpoint = webApp.GetEndpoint(launchProfileName);
    
redis.WithParentRelationship(webApp);



    


// Apps
var webhooksClient = builder.AddDotnetProject("webhooksclient", "../WebhookClient", o => o.LaunchProfileName = launchProfileName)
    .WithReference(webApp)
    .WithEnvironment("services__webhooks-api__http__0", webApp.GetEndpoint("http"))
    .WithEnvironment(context => { if (webApp.GetEndpoint("https") is { Exists: true } https) context.EnvironmentVariables["services__webhooks-api__https__0"] = https; })
    .WithEnvironment("IdentityUrl", identityEndpoint);

webApp
    .WithExternalHttpEndpoints()
    .WithUrls(c => c.Urls.ForEach(u => u.DisplayText = $"Online Store ({u.Endpoint?.EndpointName})"))
    .WithEnvironment("services__basket-api__http__0", webApp.GetEndpoint("http"))
    .WithEnvironment(context => { if (webApp.GetEndpoint("https") is { Exists: true } https) context.EnvironmentVariables["services__basket-api__https__0"] = https; })
    .WithEnvironment("services__catalog-api__http__0", webApp.GetEndpoint("http"))
    .WithEnvironment(context => { if (webApp.GetEndpoint("https") is { Exists: true } https) context.EnvironmentVariables["services__catalog-api__https__0"] = https; })
    .WithEnvironment("services__ordering-api__http__0", webApp.GetEndpoint("http"))
    .WithEnvironment(context => { if (webApp.GetEndpoint("https") is { Exists: true } https) context.EnvironmentVariables["services__ordering-api__https__0"] = https; })
    .WithReference(rabbitMq).WaitFor(rabbitMq)
    .WithEnvironment("IdentityUrl", identityEndpoint)
    // Ports for the mobile clients (ClientApp, HybridApp), apart from the launchSettings profiles; tokens issued
    // on them are checked by the same Identity, so the issuer is among the valid ones
    .WithHttpsEndpoint(port: WebAppAddress.HttpsPort, name: "mobile-https")
    .WithHttpEndpoint(port: WebAppAddress.HttpPort, name: "mobile-http")
    .WithEnvironment("Identity__ValidIssuers__0", WebAppAddress.Https)
    .WithEnvironment("ASPNETCORE_HOSTINGSTARTUPASSEMBLIES", "Basket.API;Catalog.API;Identity.API;OrderProcessor;Ordering.API;PaymentProcessor;Webhooks.API")
    .WithReference(redis)
    .WithEnvironment("Identity__Url", identityEndpoint)
    .WithReference(catalogDb)
    .WithReference(identityDb)
    .WithReference(orderDb)
    .WaitFor(orderDb)
    .WithReference(webhooksDb);

// Set UseFoundry=true to provision Microsoft Foundry for chat and embeddings.
bool useFoundry = Extensions.IsFoundryEnabled(builder.Configuration);
if (useFoundry)
{
    builder.AddFoundry(webApp, webApp);
}

bool useOllama = false;
if (useOllama)
{
    builder.AddOllama(webApp, webApp);
}

// Wire up the callback urls (self referencing)
webApp.WithEnvironment("CallBackUrl", webApp.GetEndpoint(launchProfileName));
webhooksClient.WithEnvironment("CallBackUrl", webhooksClient.GetEndpoint(launchProfileName));

// Identity has a reference to all of the apps for callback urls, this is a cyclic reference
webApp.WithEnvironment("BasketApiClient", webApp.GetEndpoint("http"))
           .WithEnvironment("OrderingApiClient", webApp.GetEndpoint("http"))
           .WithEnvironment("WebhooksApiClient", webApp.GetEndpoint("http"))
           .WithEnvironment("WebhooksWebClient", webhooksClient.GetEndpoint(launchProfileName))
           .WithEnvironment("WebAppClient", webApp.GetEndpoint(launchProfileName));

builder.Build().Run();

// For test use only.
// Looks for an environment variable that forces the use of HTTP for all the endpoints. We
// are doing this for ease of running the Playwright tests in CI.
static bool ShouldUseHttpForEndpoints()
{
    const string EnvVarName = "ESHOP_USE_HTTP_ENDPOINTS";
    var envValue = Environment.GetEnvironmentVariable(EnvVarName);

    // Attempt to parse the environment variable value; return true if it's exactly "1".
    return int.TryParse(envValue, out int result) && result == 1;
}
