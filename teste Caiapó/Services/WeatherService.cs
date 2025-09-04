using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace ClimaObra.Api.Services;

public interface IWeatherService
{
    Task<double> ObterTemperaturaCAsync(string cidade, DateTimeOffset data, CancellationToken ct);
}

internal sealed class OpenWeatherService : IWeatherService
{
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<OpenWeatherService> _logger;
    private readonly IConfiguration _cfg;

    private sealed record GeoResult(double lat, double lon);

    public OpenWeatherService(HttpClient http, IMemoryCache cache, ILogger<OpenWeatherService> logger, IConfiguration cfg)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
        _cfg = cfg;
    }

    public async Task<double> ObterTemperaturaCAsync(string cidade, DateTimeOffset data, CancellationToken ct)
    {
        try
        {
            var (lat, lon) = await GeocodeAsync(cidade, ct);
            _logger.LogInformation("[Weather] Geocode {Cidade} => lat={Lat}, lon={Lon}", cidade, lat, lon);

            var unix = data.ToUnixTimeSeconds();
            var cacheKey = $"wx:{lat:F4}:{lon:F4}:{unix}";
            if (_cache.TryGetValue(cacheKey, out double tempCached))
            {
                _logger.LogDebug("[Weather] Cache HIT para {Cidade} ({Data})", cidade, data);
                return tempCached;
            }

            var units = _cfg["OpenWeather:Units"] ?? "metric";
            var url = $"/data/3.0/onecall/timemachine?lat={lat}&lon={lon}&dt={unix}&units={units}&appid={ApiKey()}";

            using var resp = await _http.GetAsync(url, ct);
            if (resp.StatusCode == HttpStatusCode.NotFound)
                throw new InvalidOperationException($"Sem dados meteorológicos para {cidade} em {data:O}.");
            resp.EnsureSuccessStatusCode();

            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct), cancellationToken: ct);

            if (doc.RootElement.TryGetProperty("current", out var current) &&
                current.TryGetProperty("temp", out var tcur) &&
                tcur.TryGetDouble(out var temp))
            {
                _cache.Set(cacheKey, temp, TimeSpan.FromSeconds(CacheWxTtl()));
                return temp;
            }

            if (doc.RootElement.TryGetProperty("hourly", out var hourly) && hourly.GetArrayLength() > 0)
            {
                var t = hourly[0].GetProperty("temp").GetDouble();
                _cache.Set(cacheKey, t, TimeSpan.FromSeconds(CacheWxTtl()));
                return t;
            }

            throw new InvalidOperationException("Resposta do OpenWeather sem campo de temperatura.");
        }
        catch (Exception ex)
        {
            throw new ApplicationException($"Erro ao consultar clima: {ex.Message}", ex);
        }
    }

    private async Task<(double lat, double lon)> GeocodeAsync(string cidade, CancellationToken ct)
    {
        var key = $"geo:{cidade.ToLowerInvariant()}";
        if (_cache.TryGetValue(key, out GeoResult? g) && g is not null)
            return (g.lat, g.lon);

        var url = $"/geo/1.0/direct?q={Uri.EscapeDataString(cidade)}&limit=1&appid={ApiKey()}";
        using var resp = await _http.GetAsync(url, ct);
        resp.EnsureSuccessStatusCode();

        var json = await resp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        if (json.ValueKind == JsonValueKind.Array && json.GetArrayLength() > 0)
        {
            var first = json[0];
            var lat = first.GetProperty("lat").GetDouble();
            var lon = first.GetProperty("lon").GetDouble();
            var result = new GeoResult(lat, lon);
            _cache.Set(key, result, TimeSpan.FromSeconds(CacheCityTtl()));
            return (lat, lon);
        }

        throw new InvalidOperationException($"Cidade não encontrada: {cidade}");
    }

    private string ApiKey() =>
        _cfg["OpenWeather:ApiKey"] ??
        Environment.GetEnvironmentVariable("OpenWeather__ApiKey") ??
        throw new InvalidOperationException("API key do OpenWeather não configurada.");

    private int CacheCityTtl() => int.TryParse(_cfg["Processing:CacheCitySeconds"], out var v) ? v : 86400;
    private int CacheWxTtl() => int.TryParse(_cfg["Processing:CacheWeatherSeconds"], out var v) ? v : 3600;
}
