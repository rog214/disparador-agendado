using DisparadorAgendado.Api.Entities;

namespace DisparadorAgendado.Api.DTOs;

public sealed record CriarSiteDto(string Url);

public sealed record AtualizarConfiguracaoDto(int IntervaloMinutos);

public sealed record ConfiguracaoDto(
    int IntervaloMinutos,
    IReadOnlyList<int> IntervalosPermitidos,
    IReadOnlyList<SiteDto>? Sites = null);

public sealed record SiteDto(
    Guid Id,
    string Url,
    string ChaveCanonica,
    bool Pausado,
    DateTimeOffset CriadoEm,
    DateTimeOffset? UltimoDisparoEm,
    string UltimoStatus,
    int? UltimaLatenciaMs,
    int? UltimoCodigoHttp,
    string? UltimoErro,
    int TotalDisparos,
    DateTimeOffset? ProximoDisparoEm)
{
    public static SiteDto DeEntidade(SiteAgendado site) => new(
        site.Id,
        site.Url,
        site.ChaveCanonica,
        site.Pausado,
        site.CriadoEm,
        site.UltimoDisparoEm,
        site.UltimoStatus,
        site.UltimaLatenciaMs,
        site.UltimoCodigoHttp,
        site.UltimoErro,
        site.TotalDisparos,
        site.ProximoDisparoEm);
}

public sealed record ResumoDisparoDto(
    int TotalExecutados,
    int Sucessos,
    int Falhas,
    DateTimeOffset ExecutadoEm,
    IReadOnlyList<SiteDto> Sites);

public sealed record ErroDto(string Mensagem);
