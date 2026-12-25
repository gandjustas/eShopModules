using FusionModules;

var builder = WebApplication.CreateBuilder(args);

builder.AddBasicServiceDefaults();
builder.AddDefaultAuthentication();
builder.AddRedisClient("redis");

builder.Services.AddGrpc();

var app = builder.Build();
app.UseModuleRouting();

app.MapDefaultEndpoints();

app.Run();
