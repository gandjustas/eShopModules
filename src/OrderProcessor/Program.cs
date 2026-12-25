var builder = WebApplication.CreateBuilder(args);

builder.AddBasicServiceDefaults();
builder.AddNpgsqlDataSource("orderingdb");

var app = builder.Build();

app.MapDefaultEndpoints();

await app.RunAsync();
