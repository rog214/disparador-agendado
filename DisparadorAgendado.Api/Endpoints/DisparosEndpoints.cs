using System.Security.Cryptography;
using System.Text;
using DisparadorAgendado.Api.DTOs;
using DisparadorAgendado.Api.Services;

namespace DisparadorAgendado.Api.Endpoints;

public static class DisparosEndpoints
{
    public const string CabecalhoChaveCron = "X-Chave-Cron";

    public static void MapearDisparosEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/saude", async (IDisparoService disparoService, CancellationToken ct) =>
        {
            var intervaloMinutos = await disparoService.ObterIntervaloMinutosAsync(ct);
            return Results.Ok(new
            {
                status = "ok",
                intervaloMinutos,
                horarioServidor = DateTimeOffset.UtcNow,
            });
        }).WithTags("Saude");

        routes.MapGet("/api/configuracao", ObterConfiguracaoAsync)
            .WithTags("Configuracao");

        routes.MapPut("/api/configuracao", AtualizarConfiguracaoAsync)
            .WithTags("Configuracao");

        routes.MapPost("/api/disparos/executar", ExecutarCicloAgendadoAsync)
            .WithTags("Disparos");
    }

    private static async Task<IResult> ObterConfiguracaoAsync(
        IDisparoService disparoService,
        CancellationToken ct)
    {
        var intervaloMinutos = await disparoService.ObterIntervaloMinutosAsync(ct);
        return Results.Ok(new ConfiguracaoDto(
            intervaloMinutos,
            DisparoService.IntervalosPermitidos));
    }

    private static async Task<IResult> AtualizarConfiguracaoAsync(
        AtualizarConfiguracaoDto dto,
        IDisparoService disparoService,
        CancellationToken ct)
    {
        if (!DisparoService.IntervalosPermitidos.Contains(dto.IntervaloMinutos))
        {
            var opcoes = string.Join(", ", DisparoService.IntervalosPermitidos);
            return Results.BadRequest(
                new ErroDto($"Intervalo inválido. Escolha uma das opções: {opcoes} minutos."));
        }

        var resposta = await disparoService.AtualizarIntervaloMinutosAsync(dto.IntervaloMinutos, ct);
        return Results.Ok(resposta);
    }

    private static async Task<IResult> ExecutarCicloAgendadoAsync(
        HttpContext httpContext,
        IConfiguration configuracao,
        IDisparoService disparoService,
        CancellationToken ct)
    {
        var chaveEsperada = configuracao["ConfiguracaoCron:ChaveSecreta"]?.Trim();

        if (!string.IsNullOrEmpty(chaveEsperada))
        {
            var chaveRecebida = httpContext.Request.Headers[CabecalhoChaveCron].ToString().Trim();
            if (!ChavesIguais(chaveRecebida, chaveEsperada))
            {
                return Results.Json(
                    new ErroDto("Chave de agendamento inválida ou ausente."),
                    statusCode: StatusCodes.Status401Unauthorized);
            }
        }

        var resumo = await disparoService.DispararTodosAtivosAsync(somenteVencidos: true, ct);
        return Results.Ok(resumo);
    }

    private static bool ChavesIguais(string recebida, string esperada)
    {
        var bytesRecebidos = Encoding.UTF8.GetBytes(recebida);
        var bytesEsperados = Encoding.UTF8.GetBytes(esperada);
        return bytesRecebidos.Length == bytesEsperados.Length &&
               CryptographicOperations.FixedTimeEquals(bytesRecebidos, bytesEsperados);
    }
}
