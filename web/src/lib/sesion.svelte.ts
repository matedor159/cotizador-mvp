import { api } from './api';

export type Perfil = { nombre: string; correo: string; empresa: string };

export const sesion = $state<{ usuario: Perfil | null; cargada: boolean }>({ usuario: null, cargada: false });

export async function cargarSesion(): Promise<Perfil | null> {
  try {
    sesion.usuario = await api<Perfil>('/auth/yo', { redirigir: false });
  } catch {
    sesion.usuario = null;
  }
  sesion.cargada = true;
  return sesion.usuario;
}

export async function cerrarSesion() {
  try {
    await api('/auth/salir', { metodo: 'POST', redirigir: false });
  } finally {
    sesion.usuario = null;
  }
}
