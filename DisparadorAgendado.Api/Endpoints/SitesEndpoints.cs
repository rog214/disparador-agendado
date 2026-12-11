using DisparadorAgendado.Api.DTOs;
using DisparadorAgendado.Api.Services;

namespace DisparadorAgendado.Api.Endpoints;

public static class SitesEndpoints
{
    public static RouteGroupBuilder MapearSitesEndpoints(this IEndpointRouteBuilder routes)
    {
        var grupo = routes.MapGroup("/api/sites").WithTags("Sites");

        grupo.MapGet("/", ListarSitesAsync);
        grupo.MapPost("/", CriarSiteAsync);
        grupo.MapPatch("/{id:guid}/pausar", AlternarPausaAsync);
        grupo.MapPost("/{id:guid}/disparar", DispararUmSiteAsync);
        grupo.MapPost("/disparar-vencidos", DispararVencidosAsync);
        grupo.MapPost("/disparar-todos", DispararTodosAsync);
        grupo.MapDelete("/{id:guid}", RemoverSiteAsync);

        return grupo;
    }

    private static async Task<IResult> ListarSitesAsync(IDisparoService disparoService, CancellationToken ct)
    {
        var sites = await disparoService.ListarSitesAsync(ct);
        return Results.Ok(sites);
    }

    private static async Task<IResult> CriarSiteAsync(
        CriarSiteDto dto,
        IDisparoService disparoService,
        CancellationToken ct)
    {
        var resultado = await disparoService.CriarSiteAsync(dto.Url, ct);
        return resultado.Status switch
        {
            StatusOperacaoSite.Sucesso when resultado.Site is not null =>
                Results.Created($"/api/sites/{resultado.Site.Id}", resultado.Site),
            StatusOperacaoSite.Duplicado =>
                Results.Conflict(new ErroDto(resultado.Erro ?? "Site já cadastrado.")),
            _ =>
                Results.BadRequest(new ErroDto(resultado.Erro ?? "URL inválida.")),
        };
    }

    private static async Task<IResult> AlternarPausaAsync(
        Guid id,
        IDisparoService disparoService,
        CancellationToken ct)
    {
        var resultado = await disparoService.AlternarPausaAsync(id, ct);
        return MapearResultadoSite(resultado);
    }

    private static async Task<IResult> DispararUmSiteAsync(
        Guid id,
        IDisparoService disparoService,
        CancellationToken ct)
    {
        var resultado = await disparoService.DispararPorIdAsync(id, ct);
        return MapearResultadoSite(resultado);
    }

    private static async Task<IResult> DispararVencidosAsync(
        IDisparoService disparoService,
        CancellationToken ct)
    {
        var resumo = await disparoService.DispararTodosAtivosAsync(somenteVencidos: true, ct);
        return Results.Ok(resumo);
    }

    private static async Task<IResult> DispararTodosAsync(
        IDisparoService disparoService,
        CancellationToken ct)
    {
        var resumo = await disparoService.DispararTodosAtivosAsync(somenteVencidos: false, ct);
        return Results.Ok(resumo);
    }

    private static async Task<IResult> RemoverSiteAsync(
        Guid id,
        IDisparoService disparoService,
        CancellationToken ct)
    {
        var resultado = await disparoService.RemoverSiteAsync(id, ct);
        return resultado.Status == StatusOperacaoSite.NaoEncontrado
            ? Results.NotFound(new ErroDto(resultado.Erro ?? "Site não encontrado."))
            : Results.NoContent();
    }

    private static IResult MapearResultadoSite(ResultadoOperacaoSite resultado) =>
        resultado.Status switch
        {
            StatusOperacaoSite.Sucesso when resultado.Site is not null => Results.Ok(resultado.Site),
            StatusOperacaoSite.Pausado => Results.Conflict(new ErroDto(resultado.Erro ?? "Site pausado.")),
            _ => Results.NotFound(new ErroDto(resultado.Erro ?? "Site não encontrado.")),
        };
}
