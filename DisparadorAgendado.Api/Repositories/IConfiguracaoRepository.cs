using DisparadorAgendado.Api.Entities;

namespace DisparadorAgendado.Api.Repositories;

public interface IConfiguracaoRepository
{
    Task<ConfiguracaoSistema?> ObterPadraoAsync(bool somenteLeitura, CancellationToken ct);
    void Adicionar(ConfiguracaoSistema configuracao);
    Task SalvarAlteracoesAsync(CancellationToken ct);
}
