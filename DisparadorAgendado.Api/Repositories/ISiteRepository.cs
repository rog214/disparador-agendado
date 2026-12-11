using DisparadorAgendado.Api.Entities;

namespace DisparadorAgendado.Api.Repositories;

public interface ISiteRepository
{
    Task<List<SiteAgendado>> ListarTodosAsync(bool somenteLeitura, CancellationToken ct);
    Task<List<SiteAgendado>> ListarAtivosAsync(CancellationToken ct);
    Task<SiteAgendado?> ObterPorIdAsync(Guid id, CancellationToken ct);
    Task<bool> ExisteChaveCanonicaAsync(string chaveCanonica, CancellationToken ct);
    void Adicionar(SiteAgendado site);
    void Remover(SiteAgendado site);
    Task SalvarAlteracoesAsync(CancellationToken ct);
}
