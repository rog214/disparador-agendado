import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, OnDestroy, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  ConfiguracaoDto,
  ResultadoAdicaoSite,
  ResumoDisparoDto,
  SiteAgendado,
  SiteDto,
  SiteRemovido,
  StatusDisparo,
} from '../models/site-agendado.model';
import { normalizarEValidarUrl } from '../utils/normalizador-url';

const INTERVALO_SINCRONIZACAO_MS = 60 * 1000;
const INTERVALO_ESPERA_VENCIDOS_MS = 5 * 1000;

@Injectable({
  providedIn: 'root',
})
export class AgendadorService implements OnDestroy {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = environment.apiUrl.replace(/\/+$/, '');
  private readonly sitesUrl = `${this.apiBaseUrl}/sites`;
  private readonly configuracaoUrl = `${this.apiBaseUrl}/configuracao`;

  readonly intervalosPermitidos = [5, 10, 15, 25, 30, 60] as const;

  private readonly intervaloMinutosEstado = signal<number>(25);
  private readonly sitesEstado = signal<SiteAgendado[]>([]);
  private readonly idsEmExecucaoEstado = signal<ReadonlySet<string>>(new Set());
  private readonly agoraEstado = signal<number>(Date.now());
  private readonly carregandoEstado = signal<boolean>(false);
  private readonly adicionandoEstado = signal<boolean>(false);
  private readonly atualizandoCicloEstado = signal<boolean>(false);
  private readonly disparandoTodosEstado = signal<boolean>(false);
  private readonly erroApiEstado = signal<string | null>(null);
  private readonly conectadoEstado = signal<boolean>(
    typeof navigator !== 'undefined' ? navigator.onLine !== false : true,
  );

  readonly intervaloMinutos = this.intervaloMinutosEstado.asReadonly();
  readonly sites = this.sitesEstado.asReadonly();
  readonly idsEmExecucao = this.idsEmExecucaoEstado.asReadonly();
  readonly agora = this.agoraEstado.asReadonly();
  readonly carregando = this.carregandoEstado.asReadonly();
  readonly adicionando = this.adicionandoEstado.asReadonly();
  readonly atualizandoCiclo = this.atualizandoCicloEstado.asReadonly();
  readonly disparandoTodos = this.disparandoTodosEstado.asReadonly();
  readonly erroApi = this.erroApiEstado.asReadonly();
  readonly estaConectado = this.conectadoEstado.asReadonly();

  readonly totalSites = computed(() => this.sitesEstado().length);
  readonly totalAtivos = computed(() => this.sitesEstado().filter((s) => !s.pausado).length);
  readonly estaDisparandoAlgum = computed(
    () => this.idsEmExecucaoEstado().size > 0 || this.disparandoTodosEstado(),
  );

  private intervaloRelogio: ReturnType<typeof setInterval> | null = null;
  private intervaloSincronizacao: ReturnType<typeof setInterval> | null = null;
  private iniciado = false;
  private sincronizandoVencidos = false;
  private ultimoDisparoVencidosEm = 0;

  private readonly aoMudarVisibilidade = (): void => {
    if (typeof document !== 'undefined' && document.visibilityState === 'visible') {
      const agora = Date.now();
      this.agoraEstado.set(agora);
      this.verificarSitesVencidos(agora);
      void this.carregarDados(true);
    }
  };

  private readonly aoConectar = (): void => {
    this.conectadoEstado.set(true);
    const agora = Date.now();
    this.agoraEstado.set(agora);
    this.verificarSitesVencidos(agora);
    void this.carregarDados(true);
  };

  private readonly aoDesconectar = (): void => {
    this.conectadoEstado.set(false);
  };

  iniciar(): void {
    if (this.iniciado || typeof window === 'undefined') {
      return;
    }

    this.iniciado = true;
    void this.carregarDados();

    this.intervaloRelogio = setInterval(() => {
      const agora = Date.now();
      this.agoraEstado.set(agora);
      this.verificarSitesVencidos(agora);
    }, 1000);

    this.intervaloSincronizacao = setInterval(() => {
      if (this.conectadoEstado()) {
        void this.carregarDados(true);
      }
    }, INTERVALO_SINCRONIZACAO_MS);

    document.addEventListener('visibilitychange', this.aoMudarVisibilidade);
    window.addEventListener('online', this.aoConectar);
    window.addEventListener('offline', this.aoDesconectar);
  }

  ngOnDestroy(): void {
    this.parar();
  }

  parar(): void {
    if (!this.iniciado) {
      return;
    }

    this.iniciado = false;

    if (this.intervaloRelogio !== null) {
      clearInterval(this.intervaloRelogio);
      this.intervaloRelogio = null;
    }

    if (this.intervaloSincronizacao !== null) {
      clearInterval(this.intervaloSincronizacao);
      this.intervaloSincronizacao = null;
    }

    if (typeof document !== 'undefined') {
      document.removeEventListener('visibilitychange', this.aoMudarVisibilidade);
    }

    if (typeof window !== 'undefined') {
      window.removeEventListener('online', this.aoConectar);
      window.removeEventListener('offline', this.aoDesconectar);
    }
  }

  async carregarDados(silencioso = false): Promise<void> {
    if (!silencioso) {
      this.carregandoEstado.set(true);
    }

    try {
      const [config, lista] = await Promise.all([
        firstValueFrom(this.http.get<ConfiguracaoDto>(this.configuracaoUrl)),
        firstValueFrom(this.http.get<SiteDto[]>(this.sitesUrl)),
      ]);

      if (typeof config.intervaloMinutos === 'number') {
        this.intervaloMinutosEstado.set(config.intervaloMinutos);
      }

      this.sitesEstado.set(lista.map((dto) => this.mapearDto(dto)));
      this.erroApiEstado.set(null);
      this.verificarSitesVencidos(Date.now());
    } catch (erro: unknown) {
      if (!silencioso) {
        this.erroApiEstado.set(
          this.extrairMensagemErro(
            erro,
            'Não foi possível conectar ao servidor da API. Verifique se o backend está online.',
          ),
        );
      }
    } finally {
      if (!silencioso) {
        this.carregandoEstado.set(false);
      }
    }
  }

  async atualizarIntervalo(minutos: number): Promise<boolean> {
    if (this.atualizandoCicloEstado() || minutos === this.intervaloMinutosEstado()) {
      return false;
    }

    const anterior = this.intervaloMinutosEstado();
    this.intervaloMinutosEstado.set(minutos);
    this.atualizandoCicloEstado.set(true);

    try {
      const resposta = await firstValueFrom(
        this.http.put<ConfiguracaoDto>(this.configuracaoUrl, { intervaloMinutos: minutos }),
      );

      this.intervaloMinutosEstado.set(resposta.intervaloMinutos);
      if (Array.isArray(resposta.sites)) {
        this.sitesEstado.set(resposta.sites.map((dto) => this.mapearDto(dto)));
      }
      this.erroApiEstado.set(null);
      return true;
    } catch (erro: unknown) {
      this.intervaloMinutosEstado.set(anterior);
      this.erroApiEstado.set(this.extrairMensagemErro(erro, 'Erro ao atualizar o ciclo de disparo.'));
      return false;
    } finally {
      this.atualizandoCicloEstado.set(false);
    }
  }

  async adicionarSite(urlBruta: string): Promise<ResultadoAdicaoSite> {
    const validacao = normalizarEValidarUrl(urlBruta);
    if (!validacao.valido) {
      return { sucesso: false, erro: validacao.erro };
    }

    if (this.sitesEstado().some((site) => site.chaveCanonica === validacao.chaveCanonica)) {
      return {
        sucesso: false,
        duplicado: true,
        erro: 'Este site já está cadastrado na lista de disparos.',
      };
    }

    this.adicionandoEstado.set(true);

    try {
      const criado = await firstValueFrom(
        this.http.post<SiteDto>(this.sitesUrl, { url: validacao.url }),
      );
      const site = this.mapearDto(criado);
      this.sitesEstado.update((lista) => [site, ...lista.filter((item) => item.id !== site.id)]);
      this.erroApiEstado.set(null);
      return { sucesso: true, site };
    } catch (erro: unknown) {
      const duplicado = erro instanceof HttpErrorResponse && erro.status === 409;
      return {
        sucesso: false,
        duplicado,
        erro: this.extrairMensagemErro(erro, 'Não foi possível cadastrar a URL no servidor.'),
      };
    } finally {
      this.adicionandoEstado.set(false);
    }
  }

  async removerSite(id: string): Promise<SiteRemovido | null> {
    const atual = this.sitesEstado();
    const indice = atual.findIndex((site) => site.id === id);
    if (indice === -1) {
      return null;
    }

    const site = atual[indice];
    this.sitesEstado.set(atual.filter((item) => item.id !== id));

    try {
      await firstValueFrom(this.http.delete<void>(`${this.sitesUrl}/${id}`));
      this.erroApiEstado.set(null);
      return { site, indice };
    } catch (erro: unknown) {
      this.sitesEstado.set(atual);
      this.erroApiEstado.set(this.extrairMensagemErro(erro, 'Erro ao remover site no servidor.'));
      return null;
    }
  }

  async restaurarSite(removido: SiteRemovido): Promise<boolean> {
    const resultado = await this.adicionarSite(removido.site.url);
    return resultado.sucesso;
  }

  async alternarPausa(id: string): Promise<void> {
    if (this.idsEmExecucaoEstado().has(id)) {
      return;
    }

    this.alterarEmExecucao([id], true);

    try {
      const atualizado = await firstValueFrom(
        this.http.patch<SiteDto>(`${this.sitesUrl}/${id}/pausar`, {}),
      );
      this.substituirSite(this.mapearDto(atualizado));
      this.erroApiEstado.set(null);
    } catch (erro: unknown) {
      this.erroApiEstado.set(this.extrairMensagemErro(erro, 'Erro ao atualizar status do site.'));
    } finally {
      this.alterarEmExecucao([id], false);
    }
  }

  async dispararSite(id: string): Promise<void> {
    const site = this.sitesEstado().find((item) => item.id === id);
    if (!site || site.pausado || this.idsEmExecucaoEstado().has(id)) {
      return;
    }

    this.alterarEmExecucao([id], true);

    try {
      const atualizado = await firstValueFrom(
        this.http.post<SiteDto>(`${this.sitesUrl}/${id}/disparar`, {}),
      );
      this.substituirSite(this.mapearDto(atualizado));
      this.erroApiEstado.set(null);
    } catch (erro: unknown) {
      this.erroApiEstado.set(this.extrairMensagemErro(erro, 'Erro ao executar disparo no servidor.'));
    } finally {
      this.alterarEmExecucao([id], false);
    }
  }

  async dispararVencidos(idsInformados?: string[]): Promise<void> {
    if (!this.conectadoEstado() || this.sincronizandoVencidos || this.disparandoTodosEstado()) {
      return;
    }

    const agora = Date.now();
    if (agora - this.ultimoDisparoVencidosEm < INTERVALO_ESPERA_VENCIDOS_MS) {
      return;
    }

    const idsAtivos = new Set(
      this.sitesEstado()
        .filter((site) => !site.pausado)
        .map((site) => site.id),
    );

    const idsVencidos = (idsInformados ?? this.obterIdsSitesVencidos(agora)).filter((id) =>
      idsAtivos.has(id),
    );

    if (idsVencidos.length === 0) {
      return;
    }

    this.sincronizandoVencidos = true;
    this.ultimoDisparoVencidosEm = agora;
    this.alterarEmExecucao(idsVencidos, true);

    try {
      const resumo = await firstValueFrom(
        this.http.post<ResumoDisparoDto>(`${this.sitesUrl}/disparar-vencidos`, {}),
      );
      this.aplicarResumoDisparo(resumo);
      this.erroApiEstado.set(null);
    } catch {
    } finally {
      this.alterarEmExecucao(idsVencidos, false);
      this.sincronizandoVencidos = false;
    }
  }

  async dispararTodosAtivos(): Promise<void> {
    if (!this.conectadoEstado() || this.disparandoTodosEstado() || this.totalAtivos() === 0) {
      return;
    }

    this.disparandoTodosEstado.set(true);

    try {
      const resumo = await firstValueFrom(
        this.http.post<ResumoDisparoDto>(`${this.sitesUrl}/disparar-todos`, {}),
      );
      this.aplicarResumoDisparo(resumo);
      this.erroApiEstado.set(null);
    } catch (erro: unknown) {
      this.erroApiEstado.set(
        this.extrairMensagemErro(erro, 'Erro ao disparar os sites ativos no servidor.'),
      );
    } finally {
      this.disparandoTodosEstado.set(false);
    }
  }

  estaDisparando(id: string): boolean {
    return this.idsEmExecucaoEstado().has(id);
  }

  private verificarSitesVencidos(agora: number): void {
    if (!this.conectadoEstado() || this.sincronizandoVencidos || this.disparandoTodosEstado()) {
      return;
    }

    if (agora - this.ultimoDisparoVencidosEm < INTERVALO_ESPERA_VENCIDOS_MS) {
      return;
    }

    const idsVencidos = this.obterIdsSitesVencidos(agora);
    if (idsVencidos.length > 0) {
      void this.dispararVencidos(idsVencidos);
    }
  }

  private obterIdsSitesVencidos(agora: number): string[] {
    const emExecucao = this.idsEmExecucaoEstado();
    return this.sitesEstado()
      .filter((site) => !site.pausado && !emExecucao.has(site.id) && site.proximoDisparoEm <= agora)
      .map((site) => site.id);
  }

  private aplicarResumoDisparo(resumo: ResumoDisparoDto): void {
    const mapaAtualizados = new Map(
      resumo.sites.map((dto) => {
        const mapeado = this.mapearDto(dto);
        return [mapeado.id, mapeado] as const;
      }),
    );

    this.sitesEstado.update((lista) =>
      lista.map((site) => (site.pausado ? site : (mapaAtualizados.get(site.id) ?? site))),
    );
  }

  private substituirSite(atualizado: SiteAgendado): void {
    this.sitesEstado.update((lista) =>
      lista.map((site) => (site.id === atualizado.id ? atualizado : site)),
    );
  }

  private alterarEmExecucao(ids: string[], executando: boolean): void {
    this.idsEmExecucaoEstado.update((atual) => {
      const proximo = new Set(atual);
      for (const id of ids) {
        if (executando) {
          proximo.add(id);
        } else {
          proximo.delete(id);
        }
      }
      return proximo;
    });
  }

  private mapearDto(dto: SiteDto): SiteAgendado {
    const ultimoStatus: StatusDisparo =
      dto.ultimoStatus === 'ok' ? 'ok' : dto.ultimoStatus === 'erro' ? 'erro' : 'pendente';

    const criadoEm = Date.parse(dto.criadoEm) || Date.now();
    const ultimoDisparoEm = dto.ultimoDisparoEm ? Date.parse(dto.ultimoDisparoEm) : null;
    const intervaloMs = this.intervaloMinutosEstado() * 60 * 1000;
    const proximoDisparoEm = dto.proximoDisparoEm
      ? Date.parse(dto.proximoDisparoEm)
      : (ultimoDisparoEm ?? criadoEm) + intervaloMs;

    return {
      id: dto.id,
      url: dto.url,
      chaveCanonica: dto.chaveCanonica,
      pausado: dto.pausado,
      criadoEm,
      ultimoDisparoEm,
      ultimoStatus,
      ultimaLatenciaMs: dto.ultimaLatenciaMs,
      ultimoCodigoHttp: dto.ultimoCodigoHttp,
      ultimoErro: dto.ultimoErro,
      totalDisparos: dto.totalDisparos,
      proximoDisparoEm,
    };
  }

  private extrairMensagemErro(erro: unknown, padrao: string): string {
    if (erro instanceof HttpErrorResponse) {
      const corpo = erro.error as { mensagem?: unknown } | null;
      if (corpo && typeof corpo.mensagem === 'string' && corpo.mensagem.trim()) {
        return corpo.mensagem;
      }
    }
    return padrao;
  }
}
