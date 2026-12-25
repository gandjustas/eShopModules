using FusionModules;

[assembly: HostingStartup(typeof(Identity.API.Module))]

namespace Identity.API;

internal sealed class Module : ModuleBase
{
    protected override void ConfigureServices(IHostApplicationBuilder builder)
    {
        builder.AddNpgsqlDbContext<ApplicationDbContext>("identitydb");

        // Apply database migration automatically. Note that this approach is not
        // recommended for production scenarios. Consider generating SQL scripts from
        // migrations instead.
        builder.Services.AddMigration<ApplicationDbContext, UsersSeed>();
        builder.Services.AddTransient<ILoginService<ApplicationUser>, EFLoginService>();
        builder.Services.AddTransient<IRedirectService, RedirectService>();

        // MODULE-JOIN(join-default-scheme): The host's default authentication scheme is Identity.Application (src/Identity.API/Module.cs:20), WebApp (the host's own code)'s was Cookies (src/WebApp/Extensions/Extensions.cs:66): its endpoints that name no scheme authenticate with Identity.Application in the host.
        // One host has one default scheme for every module; 7 of WebApp (the host's own code)'s places name none — endpoints, code that reads the request's user or a token of the default scheme — (src/WebApp/Components/Pages/Cart/CartPage.razor:6; src/WebApp/Components/Pages/Checkout/Checkout.razor:6; src/WebApp/Components/Pages/Checkout/Checkout.razor:98; …), and a request its service accepted with Cookies the host challenges, its user and its tokens Identity.Application's.
        // Make WebApp (the host's own code)'s places listed below authenticate with Cookies, as in its service; then run join again. Where several modules' requests need several schemes, rather make the host's DefaultAuthenticateScheme and DefaultChallengeScheme policy schemes (AddPolicyScheme with a ForwardDefaultSelector) that forward WebApp (the host's own code)'s requests to Cookies: join reads them as forwarding. An endpoint that names Cookies authenticates the request again with it, and the user something else set on the request (a test host's authentication handler) is replaced.
        // At src/Identity.API/Module.cs:53, now: builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
        // At src/WebApp/Components/Pages/Cart/CartPage.razor:6, now: @attribute [Authorize]
        // At src/WebApp/Components/Pages/Checkout/Checkout.razor:6, now: @attribute [Authorize]
        // At src/WebApp/Components/Pages/Checkout/Checkout.razor:98, now: => HttpContext.User.Claims.FirstOrDefault(x => x.Type == type)?.Value;
        // At src/WebApp/Components/Pages/Item/ItemPage.razor:113, now: isLoggedIn = HttpContext?.User.Identity?.IsAuthenticated == true;
        // At src/WebApp/Components/Pages/User/LogIn.razor:3, now: @attribute [Authorize]
        // At src/WebApp/Components/Pages/User/Orders.razor:2, now: @attribute [Authorize]
        // At src/eShop.ServiceDefaults/HttpClientExtensions.cs:40, now: var accessToken = await context.GetTokenAsync("access_token");
        // Then delete this comment.
        // MODULE-JOIN(join-default-scheme): The host's default authentication scheme is Identity.Application (src/Identity.API/Module.cs:20), basket-api's was Bearer (src/eShop.ServiceDefaults/AuthenticationExtensions.cs:33): its endpoints that name no scheme authenticate with Identity.Application in the host.
        // One host has one default scheme for every module; 2 of basket-api's places name none — endpoints, code that reads the request's user or a token of the default scheme — (src/Basket.API/Extensions/ServerCallContextIdentityExtensions.cs:7; src/Basket.API/Extensions/ServerCallContextIdentityExtensions.cs:8), and a request its service accepted with Bearer the host challenges, its user and its tokens Identity.Application's.
        // Make basket-api's places listed below authenticate with Bearer, as in its service; then run join again. Where several modules' requests need several schemes, rather make the host's DefaultAuthenticateScheme and DefaultChallengeScheme policy schemes (AddPolicyScheme with a ForwardDefaultSelector) that forward basket-api's requests to Bearer: join reads them as forwarding. An endpoint that names Bearer authenticates the request again with it, and the user something else set on the request (a test host's authentication handler) is replaced.
        // At src/Identity.API/Module.cs:53, now: builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
        // At src/Basket.API/Extensions/ServerCallContextIdentityExtensions.cs:7, now: public static string? GetUserIdentity(this ServerCallContext context) => context.GetHttpContext().User.FindFirst("sub")?.Value;
        // At src/Basket.API/Extensions/ServerCallContextIdentityExtensions.cs:8, now: public static string? GetUserName(this ServerCallContext context) => context.GetHttpContext().User.FindFirst(x => x.Type == ClaimTypes.Name)?.Value;
        // Then delete this comment.
        // MODULE-JOIN(join-default-scheme): The host's default authentication scheme is Identity.Application (src/Identity.API/Module.cs:20), ordering-api's was Bearer (src/eShop.ServiceDefaults/AuthenticationExtensions.cs:33): its endpoints that name no scheme authenticate with Identity.Application in the host.
        // One host has one default scheme for every module; 3 of ordering-api's places name none — endpoints, code that reads the request's user or a token of the default scheme — (src/Ordering.API/Module.cs:21; src/Ordering.API/Infrastructure/Services/IdentityService.cs:6; src/Ordering.API/Infrastructure/Services/IdentityService.cs:9), and a request its service accepted with Bearer the host challenges, its user and its tokens Identity.Application's.
        // Make ordering-api's places listed below authenticate with Bearer, as in its service; then run join again. Where several modules' requests need several schemes, rather make the host's DefaultAuthenticateScheme and DefaultChallengeScheme policy schemes (AddPolicyScheme with a ForwardDefaultSelector) that forward ordering-api's requests to Bearer: join reads them as forwarding. An endpoint that names Bearer authenticates the request again with it, and the user something else set on the request (a test host's authentication handler) is replaced.
        // At src/Identity.API/Module.cs:53, now: builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
        // At src/Ordering.API/Module.cs:21, now: .RequireAuthorization();
        // At src/Ordering.API/Infrastructure/Services/IdentityService.cs:6, now: => context.HttpContext?.User.FindFirst("sub")?.Value;
        // At src/Ordering.API/Infrastructure/Services/IdentityService.cs:9, now: => context.HttpContext?.User.Identity?.Name;
        // Then delete this comment.
        // MODULE-JOIN(join-default-scheme): The host's default authentication scheme is Identity.Application (src/Identity.API/Module.cs:20), webhooks-api's was Bearer (src/eShop.ServiceDefaults/AuthenticationExtensions.cs:33): its endpoints that name no scheme authenticate with Identity.Application in the host.
        // One host has one default scheme for every module; 1 of webhooks-api's places name none — endpoints, code that reads the request's user or a token of the default scheme — (src/Webhooks.API/Module.cs:21), and a request its service accepted with Bearer the host challenges, its user and its tokens Identity.Application's.
        // Make webhooks-api's places listed below authenticate with Bearer, as in its service; then run join again. Where several modules' requests need several schemes, rather make the host's DefaultAuthenticateScheme and DefaultChallengeScheme policy schemes (AddPolicyScheme with a ForwardDefaultSelector) that forward webhooks-api's requests to Bearer: join reads them as forwarding. An endpoint that names Bearer authenticates the request again with it, and the user something else set on the request (a test host's authentication handler) is replaced.
        // At src/Identity.API/Module.cs:53, now: builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
        // At src/Webhooks.API/Module.cs:21, now: .RequireAuthorization();
        // Then delete this comment.
        builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();
        builder.Services.AddIdentityServer(options =>
        {
            //options.IssuerUri = "null";
            options.Authentication.CookieLifetime = TimeSpan.FromHours(2);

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
