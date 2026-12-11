import { goto } from '$app/navigation';

export class ErrorApi extends Error {
  constructor(
    public estado: number,
    mensaje: string,
    public campos: Record<string, string> = {}
  ) {
    super(mensaje);
  }
}

type Opciones = { metodo?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'; cuerpo?: unknown; redirigir?: boolean };

export async function api<T = unknown>(ruta: string, { metodo = 'GET', cuerpo, redirigir = true }: Opciones = {}): Promise<T> {
  const respuesta = await fetch(`/api${ruta}`, {
    method: metodo,
    credentials: 'same-origin',
    headers: cuerpo !== undefined ? { 'Content-Type': 'application/json' } : undefined,
    body: cuerpo !== undefined ? JSON.stringify(cuerpo) : undefined
  });

  if (respuesta.status === 401 && redirigir) {
    await goto('/login');
    throw new ErrorApi(401, 'Tu sesión terminó. Vuelve a ingresar.');
  }

  if (!respuesta.ok) {
    let mensaje = 'No se pudo completar la operación.';
    const campos: Record<string, string> = {};
    try {
      const p = await respuesta.json();
      if (p?.detail) mensaje = p.detail;
      else if (p?.title) mensaje = p.title;
      if (p?.errors) {
        for (const [clave, lista] of Object.entries(p.errors as Record<string, string[]>)) {
          const nombre = clave.charAt(0).toLowerCase() + clave.slice(1);
          campos[nombre] = lista[0];
        }
        mensaje = Object.values(campos)[0] ?? mensaje;
      }
    } catch {
      /* respuesta sin cuerpo JSON */
    }
    throw new ErrorApi(respuesta.status, mensaje, campos);
  }

  if (respuesta.status === 204) return undefined as T;
  return (await respuesta.json()) as T;
}

export function mensajeDe(e: unknown): string {
  return e instanceof ErrorApi ? e.message : 'No se pudo conectar con el servidor.';
}

export type ConfigPublica = { registroHabilitado: boolean; turnstileSiteKey: string };

export const configPublica = () =>
  api<ConfigPublica>('/config/publica', { redirigir: false }).catch(
    (): ConfigPublica => ({ registroHabilitado: true, turnstileSiteKey: '' })
  );
