
function leer(): boolean {
  try {
    return localStorage.getItem('cotizador.tema') === 'oscuro';
  } catch {
    return false;
  }
}

export const tema = $state({ oscuro: leer() });

export function aplicarTema() {
  document.documentElement.dataset.tema = tema.oscuro ? 'oscuro' : 'claro';
}

export function alternarTema() {
  tema.oscuro = !tema.oscuro;
  aplicarTema();
  try {
    localStorage.setItem('cotizador.tema', tema.oscuro ? 'oscuro' : 'claro');
  } catch {
    /* sin almacenamiento: el cambio dura hasta recargar */
  }
}
