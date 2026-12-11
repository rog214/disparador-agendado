import { Injectable, computed, effect, signal } from '@angular/core';
import { TemaAplicacao } from '../models/site-agendado.model';
import { gravarStorage, lerStorage } from '../utils/storage.util';

const CHAVE_TEMA = 'disparador_agendado.tema.v1';

@Injectable({
  providedIn: 'root',
})
export class TemaService {
  private readonly temaEstado = signal<TemaAplicacao>(this.resolverTemaInicial());

  readonly tema = this.temaEstado.asReadonly();
  readonly ehEscuro = computed(() => this.temaEstado() === 'escuro');

  constructor() {
    effect(() => {
      this.aplicarNoDocumento(this.temaEstado());
    });
  }

  alternarTema(): void {
    const proximo: TemaAplicacao = this.temaEstado() === 'escuro' ? 'claro' : 'escuro';
    this.definirTema(proximo);
  }

  definirTema(tema: TemaAplicacao): void {
    this.temaEstado.set(tema);
    gravarStorage(CHAVE_TEMA, tema);
  }

  private resolverTemaInicial(): TemaAplicacao {
    const salvo = lerStorage(CHAVE_TEMA);
    if (salvo === 'claro' || salvo === 'escuro') {
      return salvo;
    }

    if (
      typeof window !== 'undefined' &&
      typeof window.matchMedia === 'function' &&
      window.matchMedia('(prefers-color-scheme: dark)').matches
    ) {
      return 'escuro';
    }

    return 'claro';
  }

  private aplicarNoDocumento(tema: TemaAplicacao): void {
    if (typeof document === 'undefined') {
      return;
    }
    document.documentElement.setAttribute('data-tema', tema);
  }
}
