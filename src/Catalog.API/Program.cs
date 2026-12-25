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
builder.Services.AddKeyedSingleton<IFileProvider>("pics", (services, _) =>
    new PhysicalFileProvider(Path.Combine(
        Path.GetDirectoryName(typeof(global::Catalog.API.Module).Assembly.Location)!, "Pics")));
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
