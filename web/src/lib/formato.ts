const moneda = new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const cantidad = new Intl.NumberFormat('en-US', { maximumFractionDigits: 3 });

export const soles = (n: number) => `S/ ${moneda.format(n ?? 0)}`;
export const numero = (n: number) => cantidad.format(n ?? 0);

export function fecha(iso: string): string {
  const [a, m, d] = iso.slice(0, 10).split('-');
  return `${d}/${m}/${a}`;
}

export function hoyIso(): string {
  const ahora = new Date();
  const local = new Date(ahora.getTime() - ahora.getTimezoneOffset() * 60000);
  return local.toISOString().slice(0, 10);
}

export const ESTADOS = ['Borrador', 'Enviada', 'Aceptada', 'Rechazada'] as const;
export type Estado = (typeof ESTADOS)[number];

export const COLOR_ESTADO: Record<Estado, string> = {
  Borrador: 'var(--suave)',
  Enviada: 'var(--oro)',
  Aceptada: 'var(--verde)',
  Rechazada: 'var(--rojo-grafico)'
};

export const PLURAL_ESTADO: Record<Estado, string> = {
  Borrador: 'Borradores',
  Enviada: 'Enviadas',
  Aceptada: 'Aceptadas',
  Rechazada: 'Rechazadas'
};
