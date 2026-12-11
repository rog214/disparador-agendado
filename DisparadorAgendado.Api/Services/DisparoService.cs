using System.Diagnostics;
using DisparadorAgendado.Api.DTOs;
using DisparadorAgendado.Api.Entities;
using DisparadorAgendado.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DisparadorAgendado.Api.Services;

public sealed class ConfiguracaoDisparo
{
    public const string Secao = "ConfiguracaoDisparo";

    public int IntervaloMinutos { get; set; } = 25;
    public int TempoLimiteSegundos { get; set; } = 25;
    public int MaximoConcorrencia { get; set; } = 5;
    public int IntervaloVerificacaoSegundos { get; set; } = 15;

    public static int ResolverTempoLimiteSegundos(IConfiguration configuracao) =>
        Math.Clamp(configuracao.GetValue<int?>($"{Secao}:TempoLimiteSegundos") ?? 25, 5, 60);

    public static int ResolverIntervaloVerificacaoSegundos(IConfiguration configuracao) =>
        Math.Clamp(configuracao.GetValue<int?>($"{Secao}:IntervaloVerificacaoSegundos") ?? 15, 5, 300);
}

public sealed class DisparoService(
    IHttpClientFactory httpClientFactory,
    ISiteRepository siteRepository,
    IConfiguracaoRepository configuracaoRepository,
    CoordenadorDisparo coordenador,
    IConfiguration configuracao,
    ILogger<DisparoService> logger) : IDisparoService
{
    public const string NomeClienteHttp = "ClienteDisparo";
    public static readonly int[] IntervalosPermitidos = [5, 10, 15, 25, 30, 60];

    private int IntervaloPadraoMinutos
    {
        get
        {
            var valor = configuracao.GetValue<int?>($"{ConfiguracaoDisparo.Secao}:IntervaloMinutos") ?? 25;
            return IntervalosPermitidos.Contains(valor) ? valor : 25;
        }
    }

    private int TempoLimiteSegundos => ConfiguracaoDisparo.ResolverTempoLimiteSegundos(configuracao);

    private int MaximoConcorrencia =>
        Math.Clamp(configuracao.GetValue<int?>($"{ConfiguracaoDisparo.Secao}:MaximoConcorrencia") ?? 5, 1, 20);

    public async Task<List<SiteDto>> ListarSitesAsync(CancellationToken ct)
    {
        var sites = await siteRepository.ListarTodosAsync(somenteLeitura: true, ct);
        return [.. sites.Select(SiteDto.DeEntidade)];
    }

    public async Task<ResultadoOperacaoSite> CriarSiteAsync(string urlBruta, CancellationToken ct)
    {
        var validacao = NormalizadorUrl.NormalizarEValidar(urlBruta);
        if (!validacao.Valido || validacao.Url is null || validacao.ChaveCanonica is null)
        {
            return new ResultadoOperacaoSite(StatusOperacaoSite.Invalido, Erro: validacao.Erro ?? "URL inválida.");
        }

        return await coordenador.ExecutarExclusivoAsync(async token =>
        {
            if (await siteRepository.ExisteChaveCanonicaAsync(validacao.ChaveCanonica, token))
            {
                return new ResultadoOperacaoSite(
                    StatusOperacaoSite.Duplicado,
                    Erro: "Este site já está cadastrado na lista de disparos.");
            }

            var intervaloMinutos = await ObterIntervaloMinutosAsync(token);
            var agora = DateTimeOffset.UtcNow;

            var site = new SiteAgendado
            {
                Url = validacao.Url,
                ChaveCanonica = validacao.ChaveCanonica,
                CriadoEm = agora,
                UltimoStatus = "pendente",
                ProximoDisparoEm = agora.AddMinutes(intervaloMinutos),
            };

            siteRepository.Adicionar(site);

            try
            {
                await siteRepository.SalvarAlteracoesAsync(token);
            }
            catch (DbUpdateException)
            {
                return new ResultadoOperacaoSite(
                    StatusOperacaoSite.Duplicado,
                    Erro: "Este site já está cadastrado na lista de disparos.");
            }

            return new ResultadoOperacaoSite(StatusOperacaoSite.Sucesso, SiteDto.DeEntidade(site));
        }, ct);
    }

    public Task<ResultadoOperacaoSite> AlternarPausaAsync(Guid id, CancellationToken ct) =>
        coordenador.ExecutarExclusivoAsync(async token =>
        {
            var site = await siteRepository.ObterPorIdAsync(id, token);
            if (site is null)
            {
                return new ResultadoOperacaoSite(StatusOperacaoSite.NaoEncontrado, Erro: "Site não encontrado.");
            }

            site.Pausado = !site.Pausado;

            if (!site.Pausado)
            {
                var intervaloMinutos = await ObterIntervaloMinutosAsync(token);
                if (site.ProximoDisparoEm is null || site.ProximoDisparoEm <= DateTimeOffset.UtcNow)
                {
                    site.ProximoDisparoEm = DateTimeOffset.UtcNow.AddMinutes(intervaloMinutos);
                }
            }

            await siteRepository.SalvarAlteracoesAsync(token);
            return new ResultadoOperacaoSite(StatusOperacaoSite.Sucesso, SiteDto.DeEntidade(site));
        }, ct);

    public Task<ResultadoOperacaoSite> RemoverSiteAsync(Guid id, CancellationToken ct) =>
        coordenador.ExecutarExclusivoAsync(async token =>
        {
            var site = await siteRepository.ObterPorIdAsync(id, token);
            if (site is null)
            {
                return new ResultadoOperacaoSite(StatusOperacaoSite.NaoEncontrado, Erro: "Site não encontrado.");
            }

            siteRepository.Remover(site);
            await siteRepository.SalvarAlteracoesAsync(token);
            return new ResultadoOperacaoSite(StatusOperacaoSite.Sucesso);
        }, ct);

    public Task<ResultadoOperacaoSite> DispararPorIdAsync(Guid id, CancellationToken ct) =>
        coordenador.ExecutarExclusivoAsync(async token =>
        {
            var site = await siteRepository.ObterPorIdAsync(id, token);
            if (site is null)
            {
                return new ResultadoOperacaoSite(StatusOperacaoSite.NaoEncontrado, Erro: "Site não encontrado.");
            }

            if (site.Pausado)
            {
                return new ResultadoOperacaoSite(
                    StatusOperacaoSite.Pausado,
                    Erro: "Este site está pausado. Retome o agendamento antes de disparar.");
            }

            var intervaloMinutos = await ObterIntervaloMinutosAsync(token);
            await ExecutarRequisicaoAsync(site, intervaloMinutos, token);
            await siteRepository.SalvarAlteracoesAsync(token);

            return new ResultadoOperacaoSite(StatusOperacaoSite.Sucesso, SiteDto.DeEntidade(site));
        }, ct);

    public Task<ResumoDisparoDto> DispararTodosAtivosAsync(bool somenteVencidos, CancellationToken ct) =>
        coordenador.ExecutarExclusivoAsync(async token =>
        {
            var intervaloMinutos = await ObterIntervaloMinutosAsync(token);
            var agoraComTolerancia = DateTimeOffset.UtcNow.AddSeconds(2);

            var sitesAtivos = await siteRepository.ListarAtivosAsync(token);
            var alvos = somenteVencidos
                ? [.. sitesAtivos.Where(s => !s.Pausado && (s.ProximoDisparoEm is null || s.ProximoDisparoEm <= agoraComTolerancia))]
                : sitesAtivos.Where(s => !s.Pausado).ToList();

            using var semaforo = new SemaphoreSlim(MaximoConcorrencia);

            var tarefas = alvos.Select(async site =>
            {
                if (site.Pausado)
                {
                    return;
                }

                await semaforo.WaitAsync(token);
                try
                {
                    await ExecutarRequisicaoAsync(site, intervaloMinutos, token);
                }
                finally
                {
                    semaforo.Release();
                }
            });

            await Task.WhenAll(tarefas);

            if (alvos.Count > 0)
            {
                await siteRepository.SalvarAlteracoesAsync(token);
            }

            var sucessos = alvos.Count(s => s.UltimoStatus == "ok");
            var falhas = alvos.Count - sucessos;
            var dtos = sitesAtivos.Select(SiteDto.DeEntidade).ToList();

            return new ResumoDisparoDto(
                alvos.Count,
                sucessos,
                falhas,
                DateTimeOffset.UtcNow,
                dtos);
        }, ct);

    public async Task<int> ObterIntervaloMinutosAsync(CancellationToken ct)
    {
        var config = await configuracaoRepository.ObterPadraoAsync(somenteLeitura: true, ct);
        if (config is not null && IntervalosPermitidos.Contains(config.IntervaloMinutos))
        {
            return config.IntervaloMinutos;
        }

        return IntervaloPadraoMinutos;
    }

    public Task<ConfiguracaoDto> AtualizarIntervaloMinutosAsync(int intervaloMinutos, CancellationToken ct) =>
        coordenador.ExecutarExclusivoAsync(async token =>
        {
            var agora = DateTimeOffset.UtcNow;
            var config = await configuracaoRepository.ObterPadraoAsync(somenteLeitura: false, token);

            if (config is null)
            {
                configuracaoRepository.Adicionar(new ConfiguracaoSistema
                {
                    Id = ConfiguracaoSistema.IdPadrao,
                    IntervaloMinutos = intervaloMinutos,
                    AtualizadoEm = agora,
                });
            }
            else
            {
                config.IntervaloMinutos = intervaloMinutos;
                config.AtualizadoEm = agora;
            }

            var sites = await siteRepository.ListarTodosAsync(somenteLeitura: false, token);

            foreach (var site in sites)
            {
                if (site.Pausado)
                {
                    continue;
                }

                var referencia = site.UltimoDisparoEm ?? site.CriadoEm;
                var proximoCalculado = referencia.AddMinutes(intervaloMinutos);
                site.ProximoDisparoEm = proximoCalculado > agora
                    ? proximoCalculado
                    : agora.AddMinutes(intervaloMinutos);
            }

            await configuracaoRepository.SalvarAlteracoesAsync(token);

            return new ConfiguracaoDto(
                intervaloMinutos,
                IntervalosPermitidos,
                [.. sites.Select(SiteDto.DeEntidade)]);
        }, ct);

    private async Task ExecutarRequisicaoAsync(SiteAgendado site, int intervaloMinutos, CancellationToken ct)
    {
        if (site.Pausado)
        {
            return;
        }

        var cliente = httpClientFactory.CreateClient(NomeClienteHttp);
        var cronometro = Stopwatch.StartNew();

        try
        {
            using var requisicao = new HttpRequestMessage(HttpMethod.Get, site.Url);
            using var resposta = await cliente.SendAsync(
                requisicao,
                HttpCompletionOption.ResponseHeadersRead,
                ct);

            cronometro.Stop();

            var agora = DateTimeOffset.UtcNow;
            var codigo = (int)resposta.StatusCode;
            var sucesso = codigo is >= 200 and < 400;

            site.UltimoDisparoEm = agora;
            site.UltimaLatenciaMs = Math.Max(1, (int)Math.Round(cronometro.Elapsed.TotalMilliseconds));
            site.UltimoCodigoHttp = codigo;
            site.ProximoDisparoEm = agora.AddMinutes(intervaloMinutos);

            if (sucesso)
            {
                site.UltimoStatus = "ok";
                site.UltimoErro = null;
                site.TotalDisparos += 1;
            }
            else
            {
                site.UltimoStatus = "erro";
                site.UltimoErro = $"HTTP {codigo}";
            }
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            cronometro.Stop();
            RegistrarFalha(site, $"Tempo esgotado ({TempoLimiteSegundos}s)", intervaloMinutos);
        }
        catch (HttpRequestException ex)
        {
            cronometro.Stop();
            logger.LogWarning(ex, "Falha de conexão ao disparar {Url}", site.Url);
            RegistrarFalha(site, "Falha de conexão", intervaloMinutos);
        }
    }

    private static void RegistrarFalha(SiteAgendado site, string mensagem, int intervaloMinutos)
    {
        var agora = DateTimeOffset.UtcNow;
        site.UltimoDisparoEm = agora;
        site.UltimoStatus = "erro";
        site.UltimaLatenciaMs = null;
        site.UltimoCodigoHttp = null;
        site.UltimoErro = mensagem;
        site.ProximoDisparoEm = agora.AddMinutes(intervaloMinutos);
    }
}
