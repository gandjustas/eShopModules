using Microsoft.Extensions.DependencyInjection.Extensions;
using FusionModules;

[assembly: HostingStartup(typeof(Identity.API.Module))]

namespace Identity.API;

internal sealed class Module : ModuleBase
{
    protected override void ConfigureServices(IHostApplicationBuilder builder)
    {
        // The DbContext is the host's: it composes the model from the entity configurations of the modules
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IModuleSeeder, UsersSeed>());
        builder.Services.AddTransient<ILoginService<ApplicationUser>, EFLoginService>();
        builder.Services.AddTransient<IRedirectService, RedirectService>();

        builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<DbContext>()
                .AddDefaultTokenProviders();
        builder.Services.AddIdentityServer(options =>
        {
            //options.IssuerUri = "null";
            options.Authentication.CookieLifetime = TimeSpan.FromHours(2);
            // The sign-in session is Identity's cookie: the host's default scheme is the storefront's.
            options.Authentication.CookieAuthenticationScheme = IdentityConstants.ApplicationScheme;

            options.Events.RaiseErrorEvents = true;
            options.Events.RaiseInformationEvents = true;
            options.Events.RaiseFailureEvents = true;
            options.Events.RaiseSuccessEvents = true;

            // TODO: Remove this line in production.
            options.KeyManagement.Enabled = false;
        })
        .AddInMemoryIdentityResources(Config.GetResources())
        .AddInMemoryApiScopes(Config.GetApiScopes())
        .AddInMemoryApiResources(Config.GetApis())
        .AddInMemoryClients(Config.GetClients(builder.Configuration))
        .AddAspNetIdentity<ApplicationUser>()
        // TODO: Not recommended for production - you need to store your key material somewhere secure
        .AddDeveloperSigningCredential();
        builder.Services.AddTransient<IProfileService, ProfileService>();
        builder.Services.AddControllers().AddApplicationPart(typeof(Module).Assembly).AllowInternalControllers();
    }

    protected override void ConfigureRouting(IApplicationBuilder app)
    {
        app.UseIdentityServer();
    }
}
