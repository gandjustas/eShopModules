using Asp.Versioning;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;

namespace eShop.ServiceDefaults;

public static partial class Extensions
{
    public static IApplicationBuilder UseDefaultOpenApi(this WebApplication app)
    {
        var configuration = app.Configuration;
        var openApiSection = configuration.GetSection("OpenApi");

        if (!openApiSection.Exists())
        {
            return app;
        }

        app.MapOpenApi().WithDocumentPerVersion();

        if (app.Environment.IsDevelopment())
        {
            var descriptions = app.DescribeApiVersions();
            var defaultDocument = descriptions.Count > 0 ? descriptions[^1].GroupName : "v1";

            app.MapScalarApiReference(options =>
            {
                // Disable default fonts to avoid download unnecessary fonts
                options.DefaultFonts = false;

                foreach (var description in descriptions)
                {
                    options.AddDocument(description.GroupName, description.GroupName, isDefault: description.GroupName == defaultDocument);
                }
            });
            // MODULE-JOIN(route-collision): The route / is served by identity-api, catalog-api, ordering-api, webhooks-api, and one host routes it to one endpoint.
            // 2 handlers: IdentityServerHost.Quickstart.UI.HomeController.Index — identity-api; eShop.ServiceDefaults.Extensions.<UseDefaultOpenApi>b__1 — catalog-api, ordering-api, webhooks-api. The services that map one handler are one statement in one host, which join makes once: the collision is between the handlers. identity-api's conventional route ({controller=Home}/{action=Index}/{id?}) has a higher Order than an endpoint mapped to the path itself, which wins: in one host the request goes to catalog-api, ordering-api, webhooks-api, and identity-api loses / without an error.
            // Give each handler's endpoint a path of its own (a prefix: MapGroup, [Route], an area or a path base; the services of one handler keep one path), or keep one handler and delete the others' mappings.
            // At src/eShop.ServiceDefaults/OpenApi.Extensions.cs:46, now: app.MapGet("/", () => Results.Redirect($"/scalar/{defaultDocument}")).ExcludeFromDescription();
            // Then delete this comment.
            app.MapGet("/", () => Results.Redirect($"/scalar/{defaultDocument}")).ExcludeFromDescription();
        }

        return app;
    }

    public static IHostApplicationBuilder AddDefaultOpenApi(
        this IHostApplicationBuilder builder,
        IApiVersioningBuilder? apiVersioning = default)
    {
        var openApi = builder.Configuration.GetSection("OpenApi");
        var identitySection = builder.Configuration.GetSection("Identity");

        var scopes = identitySection.Exists()
            ? identitySection.GetRequiredSection("Scopes").GetChildren().ToDictionary(p => p.Key, p => p.Value)
            : new Dictionary<string, string?>();


        if (!openApi.Exists())
        {
            return builder;
        }

        if (apiVersioning is not null)
        {
            // the default format will just be ApiVersion.ToString(); for example, 1.0.
            // this will format the version as "'v'major[.minor][-status]"
            apiVersioning.AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.DefaultApiVersionParameterDescription = "The API version, in the format 'major.minor'.";
                })
                .AddOpenApi(options =>
                {
                    var document = options.Document;

                    document.ApplyApiVersionInfo(options.Description, openApi.GetRequiredValue("Document:Title"), openApi.GetRequiredValue("Document:Description"));
                    document.ApplyAuthorizationChecks([.. scopes.Keys]);
                    document.ApplySecuritySchemeDefinitions();
                    document.ApplyOperationDeprecatedStatus();
                    document.ApplyApiVersionDescription();
                });
        }

        return builder;
    }
}
