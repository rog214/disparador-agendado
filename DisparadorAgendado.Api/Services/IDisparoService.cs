using DisparadorAgendado.Api.DTOs;
using DisparadorAgendado.Api.Entities;

namespace DisparadorAgendado.Api.Services;

public enum StatusOperacaoSite
{
    Sucesso,
    NaoEncontrado,
    Pausado,
    Duplicado,
    Invalido,
}

public sealed record ResultadoOperacaoSite(
    StatusOperacaoSite Status,
    SiteDto? Site = null,
    string? Erro = null);

public interface IDisparoService
{
    Task<List<SiteDto>> ListarSitesAsync(CancellationToken ct);
    Task<ResultadoOperacaoSite> CriarSiteAsync(string urlBruta, CancellationToken ct);
    Task<ResultadoOperacaoSite> AlternarPausaAsync(Guid id, CancellationToken ct);
    Task<ResultadoOperacaoSite> RemoverSiteAsync(Guid id, CancellationToken ct);
    Task<ResultadoOperacaoSite> DispararPorIdAsync(Guid id, CancellationToken ct);
    Task<ResumoDisparoDto> DispararTodosAtivosAsync(bool somenteVencidos, CancellationToken ct);
    Task<int> ObterIntervaloMinutosAsync(CancellationToken ct);
    Task<ConfiguracaoDto> AtualizarIntervaloMinutosAsync(int intervaloMinutos, CancellationToken ct);
}
