extern alias webapp;

#nullable enable

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using eShop.ServiceDefaults;
using FusionModules.Testing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace eShop.Testing;

/// <summary>
/// The host of the storefront with the modules a test names, on a PostgreSQL container of its own. The host is WebApp: it
/// needs its own settings, and with a few modules the services of the storefront that need the others cannot be built, so
/// the provider is not validated. A test project writes its fixture as a subclass that names the modules and replaces what
/// it needs to control.
/// </summary>
public abstract class ShopApiFixture : ModularWebApplicationFactory<webapp::Program>, IAsyncLifetime
{
    private readonly IHost _app;
    private readonly IResourceBuilder<PostgresServerResource> _postgres;
    private string _postgresConnectionString = null!;

    protected ShopApiFixture(params string[] modules)
        : base(modules)
    {
        var options = new DistributedApplicationOptions { AssemblyName = GetType().Assembly.FullName, DisableDashboard = true };
        var appBuilder = DistributedApplication.CreateBuilder(options);

        // The migrations of the shared database create the vector extension of the catalog
        _postgres = appBuilder.AddPostgres("shopdb")
            .WithImage("ankane/pgvector")
            .WithImageTag("latest");
        _app = appBuilder.Build();
    }

    /// <summary>The settings of the test host, on top of the ones every test host needs.</summary>
    protected virtual void ConfigureSettings(IWebHostBuilder builder)
    {
    }

    /// <summary>The services of the test host: what the test replaces or adds.</summary>
    protected virtual void ConfigureTestServices(IServiceCollection services)
    {
    }

    /// <summary>
    /// The policy Bearer would check a token with the JwtBearer scheme. A test that puts its own user in the request
    /// only needs the user to be there.
    /// </summary>
    protected static void AcceptAnyAuthenticatedUserAsBearer(IServiceCollection services)
        => services.PostConfigure<AuthorizationOptions>(options =>
            options.AddPolicy(AuthenticationExtensions.BearerPolicy, policy => policy.RequireAuthenticatedUser()));

    protected sealed override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder
            .UseSetting("IdentityUrl", "http://identity.test")
            .UseSetting("CallBackUrl", "http://identity.test")
            .UseSetting("Identity:Url", "http://identity.test")
            .UseDefaultServiceProvider(options => options.ValidateOnBuild = false);
        ConfigureSettings(builder);
        base.ConfigureWebHost(builder);
    }

    protected sealed override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(config =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{_postgres.Resource.Name}"] = _postgresConnectionString,
                ["Identity:Url"] = "http://identity.test"
            });
        });
        builder.ConfigureServices(ConfigureTestServices);
        return base.CreateHost(builder);
    }

    public async ValueTask InitializeAsync()
    {
        await _app.StartAsync();
        _postgresConnectionString = (await _postgres.Resource.GetConnectionStringAsync())!;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _app.StopAsync();
        if (_app is IAsyncDisposable asyncDisposable)
        {
            await asyncDisposable.DisposeAsync();
        }
        else
        {
            _app.Dispose();
        }
    }
}
