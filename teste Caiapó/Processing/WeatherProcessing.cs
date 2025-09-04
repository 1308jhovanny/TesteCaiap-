using ClimaObra.Api.Models;
using ClimaObra.Api.Services;

namespace ClimaObra.Api.Processing;

public static class BusinessRules
{
    public static string ClassificarClima(double tempC)
    {
        if (tempC >= 15 && tempC <= 30) return "ótimas condições";
        if (tempC >= 10 && tempC <= 14) return "agradável";
        return "impraticável";
    }
}

public class RegistroProcessor
{
    private readonly IWeatherService _weather;

    public RegistroProcessor(IWeatherService weather)
    {
        _weather = weather;
    }

    public async Task<WeatherResponse> ProcessarAsync(WeatherRequest r, CancellationToken ct)
    {
        var temp = await _weather.ObterTemperaturaCAsync(r.Cidade, r.Data, ct);
        var cond = BusinessRules.ClassificarClima(temp);
        return new WeatherResponse(r.Id, r.ServicoExecutado, r.Data, r.Responsavel, r.Cidade, temp, cond);
    }
}
