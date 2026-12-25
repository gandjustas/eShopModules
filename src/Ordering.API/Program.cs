using FusionModules;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
// Add the authentication services to DI
builder.AddDefaultAuthentication();
builder.Services.AddHttpContextAccessor();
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

app.UseDefaultOpenApi();
app.Run();
