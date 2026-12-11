import {
  Component,
  ElementRef,
  OnDestroy,
  OnInit,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { IconeComponent } from './components/icone/icone.component';
import { SeloStatus, SiteAgendado, SiteRemovido } from './models/site-agendado.model';
import { AgendadorService } from './services/agendador.service';
import { TemaService } from './services/tema.service';
import {
  formatarContagemRegressiva,
  formatarHorario,
  formatarUrlExibicao,
  obterSeloStatus,
} from './utils/normalizador-url';

interface EstadoNotificacao {
  mensagem: string;
  permiteDesfazer: boolean;
}

@Component({
  selector: 'app-root',
  imports: [FormsModule, IconeComponent],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App implements OnInit, OnDestroy {
  protected readonly agendador = inject(AgendadorService);
  protected readonly temaService = inject(TemaService);

  protected readonly autor = {
    nome: 'Roger Fernandes',
    portfolioUrl: 'https://www.rogerfr.dev/',
  } as const;

  private readonly campoUrlRef = viewChild<ElementRef<HTMLInputElement>>('campoUrlEl');

  protected readonly valorUrl = signal('');
  protected readonly erroFormulario = signal<string | null>(null);
  protected readonly notificacao = signal<EstadoNotificacao | null>(null);

  private ultimoRemovido: SiteRemovido | null = null;
  private temporizadorNotificacao: ReturnType<typeof setTimeout> | null = null;

  protected readonly seloMotor = computed(() => {
    if (!this.agendador.estaConectado()) {
      return {
        classePonto: 'desconectado',
        texto: 'Sem conexão',
        tituloPagina: 'Sem conexão — Disparador Agendado',
      };
    }

    if (this.agendador.carregando()) {
      return {
        classePonto: 'disparando',
        texto: 'Sincronizando…',
        tituloPagina: 'Disparador Agendado',
      };
    }

    if (this.agendador.estaDisparandoAlgum()) {
      return {
        classePonto: 'disparando',
        texto: 'Disparando agora…',
        tituloPagina: 'Disparando… — Disparador Agendado',
      };
    }

    const ativos = this.agendador.totalAtivos();
    const total = this.agendador.totalSites();

    if (ativos === 0) {
      return {
        classePonto: 'pausado',
        texto: total === 0 ? 'Aguardando URLs' : 'Todos pausados',
        tituloPagina: 'Disparador Agendado',
      };
    }

    return {
      classePonto: 'ativo',
      texto: ativos === 1 ? '1 site ativo' : `${ativos} sites ativos`,
      tituloPagina: `(${ativos}) Disparador Agendado`,
    };
  });

  protected readonly rotuloBotaoTema = computed(() =>
    this.temaService.ehEscuro() ? 'Alternar para modo claro' : 'Alternar para modo escuro',
  );

  constructor() {
    effect(() => {
      if (typeof document !== 'undefined') {
        document.title = this.seloMotor().tituloPagina;
      }
    });
  }

  ngOnInit(): void {
    this.agendador.iniciar();
  }

  ngOnDestroy(): void {
    this.limparNotificacao();
  }

  protected aoDigitarUrl(valor: string): void {
    this.valorUrl.set(valor);
    if (this.erroFormulario()) {
      this.erroFormulario.set(null);
    }
  }

  protected async aoEnviar(): Promise<void> {
    if (this.agendador.adicionando()) {
      return;
    }

    this.erroFormulario.set(null);

    const resultado = await this.agendador.adicionarSite(this.valorUrl());
    if (!resultado.sucesso) {
      this.erroFormulario.set(resultado.erro);
      const campo = this.campoUrlRef()?.nativeElement;
      if (campo) {
        campo.focus();
        if (resultado.duplicado) {
          campo.select();
        }
      }
      return;
    }

    this.valorUrl.set('');
    this.exibirNotificacao('URL agendada com sucesso.', false);
  }

  protected async aoAlterarCiclo(valor: number | string): Promise<void> {
    const minutos = Number(valor);
    const atualizado = await this.agendador.atualizarIntervalo(minutos);
    if (atualizado) {
      this.exibirNotificacao(`Ciclo atualizado para ${minutos} minutos.`, false);
    }
  }

  protected alternarTema(): void {
    this.temaService.alternarTema();
  }

  protected recarregar(): void {
    void this.agendador.carregarDados();
  }

  protected dispararSite(id: string): void {
    void this.agendador.dispararSite(id);
  }

  protected dispararTodos(): void {
    void this.agendador.dispararTodosAtivos();
  }

  protected alternarPausa(id: string): void {
    void this.agendador.alternarPausa(id);
  }

  protected async removerSite(id: string): Promise<void> {
    const removido = await this.agendador.removerSite(id);
    if (!removido) {
      return;
    }

    this.ultimoRemovido = removido;
    this.exibirNotificacao(`Removido: ${formatarUrlExibicao(removido.site.url)}`, true);
  }

  protected async desfazerRemocao(): Promise<void> {
    if (!this.ultimoRemovido) {
      return;
    }

    const alvo = this.ultimoRemovido;
    this.ultimoRemovido = null;
    this.limparNotificacao();
    await this.agendador.restaurarSite(alvo);
  }

  protected seloDoSite(site: SiteAgendado): SeloStatus {
    return obterSeloStatus(site, this.agendador.estaDisparando(site.id));
  }

  protected formatarUrl(url: string): string {
    return formatarUrlExibicao(url);
  }

  protected contagemRegressiva(site: SiteAgendado): string {
    return formatarContagemRegressiva(site.proximoDisparoEm - this.agendador.agora());
  }

  protected horario(timestamp: number | null): string | null {
    return formatarHorario(timestamp);
  }

  private exibirNotificacao(mensagem: string, permiteDesfazer: boolean): void {
    this.limparNotificacao();
    this.notificacao.set({ mensagem, permiteDesfazer });

    this.temporizadorNotificacao = setTimeout(
      () => {
        this.notificacao.set(null);
        if (permiteDesfazer) {
          this.ultimoRemovido = null;
        }
      },
      permiteDesfazer ? 5500 : 3200,
    );
  }

  private limparNotificacao(): void {
    if (this.temporizadorNotificacao !== null) {
      clearTimeout(this.temporizadorNotificacao);
      this.temporizadorNotificacao = null;
    }
    this.notificacao.set(null);
  }
}
