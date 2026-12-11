<script lang="ts">
  import { goto } from '$app/navigation';
  import { page } from '$app/state';
  import { api, mensajeDe } from '$lib/api';
  import { soles, fecha, numero, ESTADOS, type Estado } from '$lib/formato';
  import type { CotizacionDetalle } from '$lib/tipos';
  import Icono from '$lib/componentes/Icono.svelte';

  let c = $state<CotizacionDetalle | null>(null);
  let error = $state('');
  let ocupado = $state(false);

  function cargar(id: string) {
    api<CotizacionDetalle>(`/cotizaciones/${id}`)
      .then((r) => ((c = r), (error = '')))
      .catch((e) => (error = mensajeDe(e)));
  }

  $effect(() => cargar(page.params.id!));

  const editable = $derived(c?.estado === 'Borrador' || c?.estado === 'Enviada');
  const vence = $derived.by(() => {
    if (!c) return '';
    const d = new Date(`${c.fecha}T12:00:00`);
    d.setDate(d.getDate() + c.validezDias);
    return d.toISOString().slice(0, 10);
  });

  async function accion(fn: () => Promise<unknown>) {
    ocupado = true;
    error = '';
    try {
      await fn();
    } catch (e) {
      error = mensajeDe(e);
    } finally {
      ocupado = false;
    }
  }

  const cambiarEstado = (estado: Estado) =>
    accion(async () => {
      await api(`/cotizaciones/${c!.id}/estado`, { metodo: 'PATCH', cuerpo: { estado } });
      cargar(c!.id);
    });

  const duplicar = () =>
    accion(async () => {
      const r = await api<{ id: string }>(`/cotizaciones/${c!.id}/duplicar`, { metodo: 'POST' });
      goto(`/cotizaciones/${r.id}`);
    });

  const eliminar = () =>
    accion(async () => {
      if (!confirm(`¿Eliminar el borrador ${c!.numero}? Esta acción no se puede deshacer.`)) return;
      await api(`/cotizaciones/${c!.id}`, { metodo: 'DELETE' });
      goto('/cotizaciones');
    });
</script>

{#if error}<div class="aviso">{error}</div>{/if}

{#if c}
  <div class="cabecera">
    <div>
      <div class="ceja">Cotizador MVP · Cotización</div>
      <h1 class="titulo-pagina">{c.numero}</h1>
      <p class="subtitulo">
        <span class="estado {c.estado}">{c.estado}</span> &nbsp;Emitida el {fecha(c.fecha)} · válida hasta el {fecha(vence)}
      </p>
    </div>
    <div class="acciones">
      <a class="boton principal" href="/api/cotizaciones/{c.id}/pdf" target="_blank" rel="noopener">
        <Icono nombre="descargar" /> Descargar PDF
      </a>
      {#if editable}<a class="boton" href="/cotizaciones/{c.id}/editar"><Icono nombre="editar" /> Editar</a>{/if}
      <button class="boton" onclick={duplicar} disabled={ocupado}><Icono nombre="copiar" /> Duplicar</button>
      {#if c.estado === 'Borrador'}
        <button class="boton peligro" onclick={eliminar} disabled={ocupado}><Icono nombre="papelera" /> Eliminar</button>
      {/if}
    </div>
  </div>

  <div class="periodos estados" role="group" aria-label="Cambiar estado">
    <span>Estado:</span>
    {#each ESTADOS as e (e)}
      <button class="periodo" class:activo={c.estado === e} disabled={ocupado} onclick={() => cambiarEstado(e)}>{e}</button>
    {/each}
  </div>

  <div class="rejilla">
    <article class="tarjeta">
      <div class="ceja">Cliente</div>
      <h2 class="cliente">{c.cliente.nombre}</h2>
      <p class="nota">
        {[c.cliente.documento && (c.cliente.documento.length === 11 ? `RUC ${c.cliente.documento}` : `DNI ${c.cliente.documento}`),
          c.cliente.contacto, c.cliente.telefono, c.cliente.correo].filter(Boolean).join(' · ')}
      </p>
    </article>
    <article class="tarjeta total">
      <div class="ceja">Total</div>
      <div class="monto">{soles(c.total)}</div>
      <p class="nota">{c.afectoIgv ? 'Incluye IGV (18%)' : 'Inafecto a IGV'}</p>
    </article>
  </div>

  <article class="tarjeta">
    <div class="tabla-envoltura">
      <table class="tabla">
        <thead>
          <tr><th>#</th><th>Descripción</th><th>Und.</th><th class="num">Cant.</th><th class="num">P. unit.</th><th class="num">Importe</th></tr>
        </thead>
        <tbody>
          {#each c.items as i (i.orden)}
            <tr>
              <td>{i.orden}</td>
              <td>{i.descripcion}{#if i.codigo}<div class="nota">{i.codigo}</div>{/if}</td>
              <td>{i.unidad}</td>
              <td class="num">{numero(i.cantidad)}</td>
              <td class="num">{soles(i.precioUnitario)}</td>
              <td class="num">{soles(i.importe)}</td>
            </tr>
          {/each}
        </tbody>
      </table>
    </div>

    <div class="pie">
      <div>
        {#if c.condiciones}<div class="ceja">Condiciones</div><p class="texto">{c.condiciones}</p>{/if}
        {#if c.notas}<div class="ceja">Notas</div><p class="texto">{c.notas}</p>{/if}
      </div>
      <dl class="totales">
        <div><dt>Subtotal</dt><dd>{soles(c.subtotal)}</dd></div>
        {#if c.descuento > 0}
          <div><dt>Descuento ({c.descuentoPorcentaje}%)</dt><dd>- {soles(c.descuento)}</dd></div>
          <div><dt>Base imponible</dt><dd>{soles(c.baseImponible)}</dd></div>
        {/if}
        <div><dt>{c.afectoIgv ? 'IGV (18%)' : 'IGV (inafecto)'}</dt><dd>{soles(c.igv)}</dd></div>
        <div class="final"><dt>Total</dt><dd>{soles(c.total)}</dd></div>
      </dl>
    </div>
  </article>
{/if}

<style>
  .acciones {
    display: flex;
    gap: 8px;
    flex-wrap: wrap;
  }
  .subtitulo {
    display: flex;
    align-items: center;
  }
  .estados {
    align-items: center;
    gap: 6px;
    margin: -14px 0 20px;
  }
  .estados span {
    color: var(--suave);
    margin-right: 6px;
  }
  .rejilla {
    display: grid;
    grid-template-columns: 2fr 1fr;
    gap: 20px;
    margin-bottom: 20px;
  }
  .cliente {
    font-size: 20px;
    margin: 6px 0 4px;
  }
  .nota {
    color: var(--suave);
    font-size: 13px;
    margin: 0;
  }
  .total {
    border-color: var(--borde-verde);
    background: var(--confirmacion);
  }
  .total .ceja,
  .total .monto {
    color: var(--verde);
  }
  .monto {
    font-size: 28px;
    font-weight: 700;
    margin: 6px 0 2px;
  }
  .pie {
    display: grid;
    grid-template-columns: 1fr 320px;
    gap: 28px;
    margin-top: 18px;
  }
  .texto {
    color: var(--suave);
    white-space: pre-line;
    margin: 4px 0 14px;
  }
  .totales {
    margin: 0;
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .totales div {
    display: flex;
    justify-content: space-between;
    font-variant-numeric: tabular-nums;
  }
  .totales dt {
    color: var(--suave);
  }
  .totales dd {
    margin: 0;
  }
  .final {
    padding: 12px 14px;
    border-radius: 10px;
    border: 1px solid var(--borde-verde);
    background: var(--confirmacion);
    font-weight: 700;
    font-size: 17px;
  }
  .final dt,
  .final dd {
    color: var(--verde) !important;
  }
  @media (max-width: 900px) {
    .rejilla,
    .pie {
      grid-template-columns: 1fr;
    }
  }
</style>
