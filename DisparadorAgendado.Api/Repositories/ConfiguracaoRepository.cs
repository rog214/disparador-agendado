using DisparadorAgendado.Api.Data;
using DisparadorAgendado.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace DisparadorAgendado.Api.Repositories;

public sealed class ConfiguracaoRepository(AppDbContext contexto) : IConfiguracaoRepository
{
    public Task<ConfiguracaoSistema?> ObterPadraoAsync(bool somenteLeitura, CancellationToken ct)
    {
        IQueryable<ConfiguracaoSistema> consulta = contexto.Configuracoes;
        if (somenteLeitura)
        {
            consulta = consulta.AsNoTracking();
        }

        return consulta.FirstOrDefaultAsync(c => c.Id == ConfiguracaoSistema.IdPadrao, ct);
    }

    public void Adicionar(ConfiguracaoSistema configuracao) => contexto.Configuracoes.Add(configuracao);

    public Task SalvarAlteracoesAsync(CancellationToken ct) => contexto.SaveChangesAsync(ct);
}
