using eShop.WebApp.Components;
using eShop.ServiceDefaults;
using FusionModules;

var builder = WebApplication.CreateBuilder(args).ValidateModules();

builder.AddServiceDefaults();

builder.Services.AddRazorComponents().AddInteractiveServerComponents();

builder.AddApplicationServices();

builder.AddDefaultAuthentication();
builder.AddRedisClient("redis");
builder.Services.AddGrpc();
builder.Services.AddControllersWithViews();
builder.AddNpgsqlDataSource("orderingdb");
builder.Services.AddHttpContextAccessor();
builder.Services.AddProblemDetails();
var withApiVersioning = builder.Services.AddApiVersioning(options =>
{
    // Include "api-supported-versions" and "api-deprecated-versions" headers in all responses
    options.ReportApiVersions = true;
});
builder.AddDefaultOpenApi(withApiVersioning);
var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.MapForwarder("/product-images/{id}", "https+http://catalog-api", "/api/catalog/items/{id}/pic");

app.UseStatusCodePages();
app.UseCookiePolicy(new CookiePolicyOptions { MinimumSameSitePolicy = SameSiteMode.Lax });
app.UseModuleRouting();
app.UseDefaultOpenApi();
app.MapDefaultControllerRoute();
app.Run();
