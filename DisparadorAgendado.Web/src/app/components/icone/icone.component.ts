import { Component, input } from '@angular/core';

export type NomeIcone =
  | 'pulso'
  | 'globo'
  | 'mais'
  | 'relogio'
  | 'raio'
  | 'carregando'
  | 'pausar'
  | 'reproduzir'
  | 'lixeira'
  | 'sol'
  | 'lua'
  | 'seta-externa';

@Component({
  selector: 'app-icone',
  template: `
    <svg
      [attr.width]="tamanho()"
      [attr.height]="tamanho()"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      [attr.stroke-width]="espessura()"
      stroke-linecap="round"
      stroke-linejoin="round"
      aria-hidden="true"
    >
      @switch (nome()) {
        @case ('pulso') {
          <path d="M22 12h-4l-3 9L9 3l-3 9H2" />
        }
        @case ('globo') {
          <circle cx="12" cy="12" r="10" />
          <path d="M2 12h20" />
          <path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z" />
        }
        @case ('mais') {
          <path d="M12 5v14" />
          <path d="M5 12h14" />
        }
        @case ('relogio') {
          <circle cx="12" cy="12" r="10" />
          <polyline points="12 6 12 12 16 14" />
        }
        @case ('raio') {
          <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2" />
        }
        @case ('carregando') {
          <path d="M21 12a9 9 0 1 1-6.219-8.56" />
        }
        @case ('pausar') {
          <rect x="6" y="4" width="4" height="16" />
          <rect x="14" y="4" width="4" height="16" />
        }
        @case ('reproduzir') {
          <polygon points="5 3 19 12 5 21 5 3" />
        }
        @case ('lixeira') {
          <polyline points="3 6 5 6 21 6" />
          <path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6" />
          <path d="M10 11v6" />
          <path d="M14 11v6" />
          <path d="M9 6V4a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v2" />
        }
        @case ('sol') {
          <circle cx="12" cy="12" r="4" />
          <path d="M12 2v2" />
          <path d="M12 20v2" />
          <path d="m4.93 4.93 1.41 1.41" />
          <path d="m17.66 17.66 1.41 1.41" />
          <path d="M2 12h2" />
          <path d="M20 12h2" />
          <path d="m6.34 17.66-1.41 1.41" />
          <path d="m19.07 4.93-1.41 1.41" />
        }
        @case ('lua') {
          <path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z" />
        }
        @case ('seta-externa') {
          <path d="M7 17 17 7" />
          <path d="M7 7h10v10" />
        }
      }
    </svg>
  `,
  styles: [':host { display: inline-flex; align-items: center; justify-content: center; }'],
})
export class IconeComponent {
  readonly nome = input.required<NomeIcone>();
  readonly tamanho = input<number>(15);
  readonly espessura = input<number>(1.9);
}
