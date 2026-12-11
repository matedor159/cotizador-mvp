<script lang="ts">
  import { soles } from '$lib/formato';

  type Punto = { etiqueta: string; cotizado: number; aceptado: number };
  let { datos }: { datos: Punto[] } = $props();

  let ancho = $state(600);
  const alto = 220;
  const izq = 56;
  const abajo = 28;
  const arriba = 8;

  const maximo = $derived.by(() => {
    const crudo = Math.max(1, ...datos.map((d) => Math.max(d.cotizado, d.aceptado))) / 4;
    const mag = 10 ** Math.floor(Math.log10(crudo));
    const n = crudo / mag;
    const paso = (n <= 1 ? 1 : n <= 2 ? 2 : n <= 2.5 ? 2.5 : n <= 5 ? 5 : 10) * mag;
    return paso * 4;
  });
  const marcas = $derived([0, 0.25, 0.5, 0.75, 1].map((f) => f * maximo));
  const util = $derived(Math.max(100, ancho - izq - 8));
  const banda = $derived(util / Math.max(1, datos.length));
  const barra = $derived(Math.max(3, Math.min(18, banda / 3)));
  const cadaCuanto = $derived(Math.max(1, Math.ceil(datos.length / Math.max(1, Math.floor(util / 64)))));

  const y = (v: number) => arriba + (alto - arriba - abajo) * (1 - v / maximo);
  const corto = (v: number) => (v >= 1000 ? `${(v / 1000).toLocaleString('en-US', { maximumFractionDigits: 1 })}k` : `${v}`);
</script>

<div class="leyenda-barras">
  <span><i style="background: var(--oro)"></i>Cotizado</span>
  <span><i style="background: var(--azul)"></i>Aceptado</span>
</div>

<div bind:clientWidth={ancho}>
  <svg width={ancho} height={alto} role="img" aria-label="Montos cotizados y aceptados por fecha">
    {#each marcas as m (m)}
      <line x1={izq} x2={ancho - 8} y1={y(m)} y2={y(m)} class="guia" />
      <text x={izq - 12} y={y(m) + 4} text-anchor="end" class="eje">{corto(m)}</text>
    {/each}
    {#each datos as d, i (d.etiqueta)}
      {@const cx = izq + banda * i + banda / 2}
      {#if d.cotizado > 0}
        <rect x={cx - barra - 1} y={y(d.cotizado)} width={barra} height={y(0) - y(d.cotizado)} fill="var(--oro)">
          <title>{d.etiqueta} · Cotizado {soles(d.cotizado)}</title>
        </rect>
      {/if}
      {#if d.aceptado > 0}
        <rect x={cx + 1} y={y(d.aceptado)} width={barra} height={y(0) - y(d.aceptado)} fill="var(--azul)">
          <title>{d.etiqueta} · Aceptado {soles(d.aceptado)}</title>
        </rect>
      {/if}
      {#if i % cadaCuanto === 0}
        <text x={cx} y={alto - 6} text-anchor="middle" class="eje">{d.etiqueta}</text>
      {/if}
    {/each}
  </svg>
</div>

<style>
  .leyenda-barras {
    display: flex;
    gap: 24px;
    font-size: 13px;
    margin: 14px 0 18px;
  }
  .leyenda-barras span:last-child {
    color: var(--azul-texto);
  }
  .leyenda-barras i {
    display: inline-block;
    width: 9px;
    height: 9px;
    margin-right: 6px;
  }
  svg {
    display: block;
    overflow: visible;
  }
  .guia {
    stroke: var(--borde-oro);
    stroke-dasharray: 3 3;
    stroke-width: 1;
  }
  .eje {
    fill: var(--texto);
    font-size: 12px;
  }
</style>
