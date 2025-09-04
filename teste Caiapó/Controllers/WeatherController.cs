using Microsoft.AspNetCore.Mvc;
using ClimaObra.Api.Models;
using ClimaObra.Api.Processing;

namespace ClimaObra.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WeatherController : ControllerBase
{
    private readonly RegistroProcessor _processor;

    public WeatherController(RegistroProcessor processor) => _processor = processor;

    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "ok" });

    [HttpPost("processar")]
    public async Task<IActionResult> Processar(List<WeatherRequest> registros, CancellationToken ct)
    {
        if (registros == null || registros.Count == 0)
            return BadRequest(new { error = "Lote vazio." });

        var results = new List<WeatherResponse>();

        foreach (var r in registros)
        {
            try
            {
                results.Add(await _processor.ProcessarAsync(r, ct));
            }
            catch (Exception ex)
            {
                results.Add(new WeatherResponse(
                    r.Id,
                    r.ServicoExecutado,
                    r.Data,
                    r.Responsavel,
                    r.Cidade,
                    double.NaN,
                    $"erro: {ex.Message}"
                ));
            }
        }

        return Ok(results);
    }

    [HttpGet("exemplo")]
    public IActionResult Exemplo() => Ok(new[]
    {
        new WeatherRequest("1","Fundação", DateTimeOffset.UtcNow, "João", "São Paulo"),
        new WeatherRequest("2","Alvenaria", DateTimeOffset.UtcNow.AddHours(1), "Maria", "Curitiba")
    });
}
