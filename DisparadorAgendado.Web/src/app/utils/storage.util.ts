export function lerStorage(chave: string): string | null {
  try {
    if (typeof localStorage === 'undefined') {
      return null;
    }
    return localStorage.getItem(chave);
  } catch {
    return null;
  }
}

export function gravarStorage(chave: string, valor: string): void {
  try {
    if (typeof localStorage === 'undefined') {
      return;
    }
    localStorage.setItem(chave, valor);
  } catch {
  }
}
