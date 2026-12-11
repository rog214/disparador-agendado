import {
  ResultadoValidacaoUrl,
  SeloStatus,
  SiteAgendado,
} from '../models/site-agendado.model';

const REGEX_ESQUEMA_EXPLICITO = /^[a-zA-Z][a-zA-Z0-9+.-]*:(?!\d+(?:[/?#]|$))/;

export function gerarChaveCanonica(urlAnalisada: URL): string {
  const dominio = urlAnalisada.hostname.toLowerCase().replace(/^www\./, '');
  const portaPadrao =
    (urlAnalisada.protocol === 'http:' && urlAnalisada.port === '80') ||
    (urlAnalisada.protocol === 'https:' && urlAnalisada.port === '443');
  const porta = urlAnalisada.port && !portaPadrao ? `:${urlAnalisada.port}` : '';
  const caminho = urlAnalisada.pathname.replace(/\/+$/, '');
  return `${dominio}${porta}${caminho}${urlAnalisada.search}`;
}

export function normalizarEValidarUrl(valorBruto: string): ResultadoValidacaoUrl {
  const textoLimpo = valorBruto.trim();

  if (!textoLimpo) {
    return {
      valido: false,
      erro: 'Informe a URL do site que deseja agendar.',
    };
  }

  const comProtocolo = REGEX_ESQUEMA_EXPLICITO.test(textoLimpo)
    ? textoLimpo
    : `https://${textoLimpo}`;

  let urlAnalisada: URL;
  try {
    urlAnalisada = new URL(comProtocolo);
  } catch {
    return {
      valido: false,
      erro: 'Endereço inválido. Use um formato como https://seu-projeto.com',
    };
  }

  if (urlAnalisada.protocol !== 'http:' && urlAnalisada.protocol !== 'https:') {
    return {
      valido: false,
      erro: 'Apenas endereços HTTP ou HTTPS são suportados.',
    };
  }

  if (urlAnalisada.username || urlAnalisada.password) {
    return {
      valido: false,
      erro: 'Endereço inválido. Use um formato como https://seu-projeto.com',
    };
  }

  const { hostname } = urlAnalisada;
  if (!hostname || !hostname.includes('.') || hostname.startsWith('.') || hostname.endsWith('.')) {
    return {
      valido: false,
      erro: 'Informe um domínio completo, como https://seu-projeto.com',
    };
  }

  return {
    valido: true,
    url: urlAnalisada.href,
    chaveCanonica: gerarChaveCanonica(urlAnalisada),
  };
}

export function formatarUrlExibicao(url: string): string {
  return url.replace(/^https?:\/\//i, '').replace(/\/$/, '');
}

export function formatarContagemRegressiva(msRestantes: number): string {
  const segundos = Math.max(0, Math.ceil(msRestantes / 1000));
  const minutos = Math.floor(segundos / 60);
  const restoSegundos = segundos % 60;
  return `${String(minutos).padStart(2, '0')}:${String(restoSegundos).padStart(2, '0')}`;
}

export function formatarHorario(timestamp: number | null): string | null {
  if (!timestamp) {
    return null;
  }

  try {
    return new Intl.DateTimeFormat('pt-BR', {
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit',
    }).format(new Date(timestamp));
  } catch {
    return new Date(timestamp).toLocaleTimeString();
  }
}

export function obterSeloStatus(site: SiteAgendado, disparando: boolean): SeloStatus {
  if (disparando) {
    return { classePonto: 'disparando', classeEtiqueta: 'estado-disparando', rotulo: 'Disparando…' };
  }

  if (site.pausado) {
    return { classePonto: 'pausado', classeEtiqueta: 'estado-pausado', rotulo: 'Pausado' };
  }

  if (site.ultimoStatus === 'ok') {
    return { classePonto: 'ativo', classeEtiqueta: 'estado-ok', rotulo: 'Ativo' };
  }

  if (site.ultimoStatus === 'erro') {
    return { classePonto: 'erro', classeEtiqueta: 'estado-erro', rotulo: 'Falha' };
  }

  return { classePonto: '', classeEtiqueta: 'estado-pendente', rotulo: 'Agendado' };
}
