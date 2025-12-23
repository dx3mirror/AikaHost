using Aika.Host.Extensions;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var configuration = builder.Configuration;

services.AddLogging(configuration);
services.AddBusPipline();
await services.LoadPluginsAsync(configuration);

var app = builder.Build();

app.Run();