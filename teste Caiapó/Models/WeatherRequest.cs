namespace ClimaObra.Api.Models;

public record WeatherRequest(
    string Id,
    string ServicoExecutado,
    DateTimeOffset Data,
    string Responsavel,
    string Cidade
);

public record WeatherResponse(
    string Id,
    string ServicoExecutado,
    DateTimeOffset Data,
    string Responsavel,
    string Cidade,
    double TemperaturaC,
    string Condicao
);
