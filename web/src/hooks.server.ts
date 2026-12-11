import type { Handle } from '@sveltejs/kit';
import { env } from '$env/dynamic/private';

const API_URL = env.API_URL || 'http://localhost:5080';

const OMITIR = new Set([
  'host', 'connection', 'keep-alive', 'transfer-encoding', 'upgrade', 'te', 'trailer',
  'proxy-authorization', 'x-forwarded-for', 'x-forwarded-proto', 'x-forwarded-host', 'forwarded'
]);

async function reenviarAApi(event: Parameters<Handle>[0]['event']): Promise<Response> {
  const destino = new URL(event.url.pathname + event.url.search, API_URL);
  const encabezados = new Headers();
  event.request.headers.forEach((valor, nombre) => {
    if (!OMITIR.has(nombre.toLowerCase())) encabezados.set(nombre, valor);
  });
  encabezados.set('x-forwarded-for', event.getClientAddress());
  encabezados.set('x-forwarded-proto', event.url.protocol.replace(':', ''));

  const conCuerpo = !['GET', 'HEAD'].includes(event.request.method);
  let respuesta: Response;
  try {
    respuesta = await fetch(destino, {
      method: event.request.method,
      headers: encabezados,
      body: conCuerpo ? await event.request.arrayBuffer() : undefined,
      redirect: 'manual'
    });
  } catch {
    return Response.json({ title: 'El servicio no está disponible. Intenta en unos segundos.' }, { status: 502 });
  }

  const salida = new Headers(respuesta.headers);
  salida.delete('content-encoding');
  salida.delete('content-length');
  salida.delete('transfer-encoding');
  return new Response(respuesta.body, { status: respuesta.status, statusText: respuesta.statusText, headers: salida });
}

export const handle: Handle = async ({ event, resolve }) => {
  const respuesta = event.url.pathname.startsWith('/api/') ? await reenviarAApi(event) : await resolve(event);

  try {
    respuesta.headers.set('X-Frame-Options', 'DENY');
    respuesta.headers.set('X-Content-Type-Options', 'nosniff');
    respuesta.headers.set('Referrer-Policy', 'strict-origin-when-cross-origin');
    respuesta.headers.set('Permissions-Policy', 'camera=(), microphone=(), geolocation=()');
    if (event.url.protocol === 'https:')
      respuesta.headers.set('Strict-Transport-Security', 'max-age=31536000; includeSubDomains');
  } catch {
    /* algunas respuestas tienen encabezados inmutables */
  }
  return respuesta;
};
