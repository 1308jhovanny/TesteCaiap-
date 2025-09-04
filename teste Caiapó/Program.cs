using ClimaObra.Api.Services;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// MemoryCache
builder.Services.AddMemoryCache();

// HttpClient para OpenWeatherService
builder.Services.AddHttpClient<IWeatherService, OpenWeatherService>(client =>
{
    var baseUrl = builder.Configuration["OpenWeather:BaseUrl"];
    if (string.IsNullOrWhiteSpace(baseUrl))
        throw new InvalidOperationException("BaseUrl do OpenWeather não configurado.");
    client.BaseAddress = new Uri(baseUrl);
});

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ClimaObra API",
        Version = "v1",
        Description = "API para consulta de clima em obras"
    });
});

var app = builder.Build();

// Middlewares
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "ClimaObra API v1");
    });
}

app.UseHttpsRedirection();
app.MapControllers();
app.Run();
