export type StatusDisparo = 'pendente' | 'ok' | 'erro';

export type TemaAplicacao = 'claro' | 'escuro';

export interface SiteAgendado {
  id: string;
  url: string;
  chaveCanonica: string;
  pausado: boolean;
  criadoEm: number;
  ultimoDisparoEm: number | null;
  ultimoStatus: StatusDisparo;
  ultimaLatenciaMs: number | null;
  ultimoCodigoHttp: number | null;
  ultimoErro: string | null;
  totalDisparos: number;
  proximoDisparoEm: number;
}

export interface SiteDto {
  id: string;
  url: string;
  chaveCanonica: string;
  pausado: boolean;
  criadoEm: string;
  ultimoDisparoEm: string | null;
  ultimoStatus: string;
  ultimaLatenciaMs: number | null;
  ultimoCodigoHttp: number | null;
  ultimoErro: string | null;
  totalDisparos: number;
  proximoDisparoEm: string | null;
}

export interface ResumoDisparoDto {
  totalExecutados: number;
  sucessos: number;
  falhas: number;
  executadoEm: string;
  sites: SiteDto[];
}

export interface ConfiguracaoDto {
  intervaloMinutos: number;
  intervalosPermitidos: number[];
  sites?: SiteDto[] | null;
}

export interface SiteRemovido {
  site: SiteAgendado;
  indice: number;
}

export interface SeloStatus {
  classePonto: string;
  classeEtiqueta: string;
  rotulo: string;
}

export type ResultadoValidacaoUrl =
  | { valido: true; url: string; chaveCanonica: string }
  | { valido: false; erro: string };

export type ResultadoAdicaoSite =
  | { sucesso: true; site: SiteAgendado }
  | { sucesso: false; erro: string; duplicado?: boolean };
