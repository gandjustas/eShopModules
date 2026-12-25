using FusionModules;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
if (!(builder.Environment.IsBuild()))
{
    if (builder.Configuration["OllamaEnabled"] is string ollamaEnabled && bool.Parse(ollamaEnabled))
    {
        builder.AddOllamaApiClient("embedding")
            .AddEmbeddingGenerator();
    }
    else if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("textEmbeddingModel")))
    {
        builder.AddOpenAIClientFromConfiguration("textEmbeddingModel")
            .AddEmbeddingGenerator();
    }
}
// MODULE-JOIN(content-root): catalog-api finds files by its content root, and one host's content root is the host's folder.
// In one host ContentRootPath and WebRootPath are the host project's: the files catalog-api keeps in its own folder are not found there.
// Find the module's files by its own assembly's folder (Path.GetDirectoryName(typeof(global::Catalog.API.Module).Assembly.Location)), each file it reads copied to the output — <Content Update="<the file>" CopyToOutputDirectory="PreserveNewest" /> (or None Update) in its project file —, or as embedded resources; or copy them to the host. A parameter that read the content root and nothing else then (IWebHostEnvironment env of a primary constructor) goes too: unread, it is CS9113, an error under TreatWarningsAsErrors.
// At src/Catalog.API/Program.cs:29, now: services.GetRequiredService<IWebHostEnvironment>().ContentRootPath, "Pics")));
// At src/Catalog.API/Infrastructure/CatalogContextSeed.cs:16, now: var contentRootPath = env.ContentRootPath;
// At src/Catalog.API/Infrastructure/CatalogContextSeed.cs:17, now: var picturePath = env.WebRootPath;
// Then delete this comment.
builder.Services.AddKeyedSingleton<IFileProvider>("pics", (services, _) =>
    new PhysicalFileProvider(Path.Combine(
        services.GetRequiredService<IWebHostEnvironment>().ContentRootPath, "Pics")));
builder.Services.AddProblemDetails();

var withApiVersioning = builder.Services.AddApiVersioning(options =>
{
    // Include "api-supported-versions" and "api-deprecated-versions" headers in all responses
    options.ReportApiVersions = true;
});

builder.AddDefaultOpenApi(withApiVersioning);

var app = builder.Build();
app.UseModuleRouting();

app.MapDefaultEndpoints();

app.UseStatusCodePages();

app.UseDefaultOpenApi();
app.Run();
