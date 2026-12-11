<script lang="ts">
  type Parte = { etiqueta: string; valor: number; color: string };
  let { partes, total }: { partes: Parte[]; total: number } = $props();

  const r = 88;
  const circ = 2 * Math.PI * r;
  const suma = $derived(partes.reduce((a, p) => a + p.valor, 0));
  const arcos = $derived.by(() => {
    let acumulado = 0;
    return partes
      .filter((p) => p.valor > 0)
      .map((p) => {
        const largo = (p.valor / suma) * circ;
        const arco = { ...p, largo, inicio: acumulado };
        acumulado += largo;
        return arco;
      });
  });
</script>

<div class="dona">
  <svg viewBox="0 0 220 220" width="210" height="210" role="img" aria-label="Cotizaciones por estado">
    <circle cx="110" cy="110" r={r} fill="none" stroke="var(--borde)" stroke-width="30" />
    {#each arcos as a (a.etiqueta)}
      <circle
        cx="110"
        cy="110"
        r={r}
        fill="none"
        stroke={a.color}
        stroke-width="30"
        stroke-dasharray="{a.largo} {circ - a.largo}"
        stroke-dashoffset={-a.inicio}
        transform="rotate(-90 110 110)"
      >
        <title>{a.etiqueta}: {a.valor}</title>
      </circle>
    {/each}
    <text x="110" y="114" text-anchor="middle" class="total">{total}</text>
    <text x="110" y="138" text-anchor="middle" class="sub">Total</text>
  </svg>
  <div class="leyenda-dona">
    {#each partes as p (p.etiqueta)}
      <span><i style="background: {p.color}"></i>{p.etiqueta}<b>{p.valor}</b></span>
    {/each}
  </div>
</div>

<style>
  .dona {
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 16px;
    padding-top: 12px;
  }
  .total {
    fill: var(--texto);
    font-size: 34px;
    font-weight: 700;
  }
  .sub {
    fill: var(--suave);
    font-size: 13px;
  }
  .leyenda-dona {
    display: flex;
    flex-wrap: wrap;
    justify-content: center;
    gap: 6px 22px;
    font-size: 13px;
  }
  .leyenda-dona i {
    display: inline-block;
    width: 7px;
    height: 7px;
    border-radius: 50%;
    margin-right: 6px;
    vertical-align: middle;
  }
  .leyenda-dona b {
    font-weight: 400;
    color: var(--suave);
    margin-left: 8px;
  }
</style>
