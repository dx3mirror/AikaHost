using Aika.Host.Extensions;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var configuration = builder.Configuration;

configuration.AddJsonFile("aika-config.json");

await services.LoadPluginsAsync(configuration);

var app = builder.Build();

app.Run();