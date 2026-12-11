using DisparadorAgendado.Api.Data;
using DisparadorAgendado.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace DisparadorAgendado.Api.Repositories;

public sealed class SiteRepository(AppDbContext contexto) : ISiteRepository
{
    public async Task<List<SiteAgendado>> ListarTodosAsync(bool somenteLeitura, CancellationToken ct)
    {
        IQueryable<SiteAgendado> consulta = contexto.Sites;
        if (somenteLeitura)
        {
            consulta = consulta.AsNoTracking();
        }

        var sites = await consulta.ToListAsync(ct);
        return OrdenarPorCriacaoDescendente(sites);
    }

    public async Task<List<SiteAgendado>> ListarAtivosAsync(CancellationToken ct)
    {
        var ativos = await contexto.Sites
            .Where(s => !s.Pausado)
            .ToListAsync(ct);

        return OrdenarPorCriacaoDescendente(ativos);
    }

    public Task<SiteAgendado?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        contexto.Sites.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<bool> ExisteChaveCanonicaAsync(string chaveCanonica, CancellationToken ct) =>
        contexto.Sites.AnyAsync(s => s.ChaveCanonica == chaveCanonica, ct);

    public void Adicionar(SiteAgendado site) => contexto.Sites.Add(site);

    public void Remover(SiteAgendado site) => contexto.Sites.Remove(site);

    public Task SalvarAlteracoesAsync(CancellationToken ct) => contexto.SaveChangesAsync(ct);

    private static List<SiteAgendado> OrdenarPorCriacaoDescendente(IEnumerable<SiteAgendado> sites) =>
        [.. sites.OrderByDescending(s => s.CriadoEm)];
}
