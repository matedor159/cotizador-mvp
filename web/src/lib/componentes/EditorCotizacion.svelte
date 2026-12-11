<script lang="ts">
  import { onMount } from 'svelte';
  import { goto } from '$app/navigation';
  import { api, ErrorApi, mensajeDe } from '$lib/api';
  import { soles, hoyIso } from '$lib/formato';
  import type { Cliente, CotizacionDetalle, Empresa, Producto } from '$lib/tipos';
  import Icono from './Icono.svelte';

  let { cotizacion = null }: { cotizacion?: CotizacionDetalle | null } = $props();

  type Fila = { productoId: string; descripcion: string; unidad: string; cantidad: number; precioUnitario: number };

  let clientes = $state<Cliente[]>([]);
  let productos = $state<Producto[]>([]);
  let cargando = $state(true);
  let guardando = $state(false);
  let error = $state('');
  let campos = $state<Record<string, string>>({});

  let clienteId = $state(cotizacion?.cliente.id ?? '');
  let fechaCot = $state(cotizacion?.fecha ?? hoyIso());
  let validezDias = $state(cotizacion?.validezDias ?? 15);
  let afectoIgv = $state(cotizacion?.afectoIgv ?? true);
  let descuentoPorcentaje = $state(cotizacion?.descuentoPorcentaje ?? 0);
  let condiciones = $state(cotizacion?.condiciones ?? '');
  let notas = $state(cotizacion?.notas ?? '');
  let filas = $state<Fila[]>(
    cotizacion?.items.map((i) => ({
      productoId: i.productoId ?? '',
      descripcion: i.descripcion,
      unidad: i.unidad,
      cantidad: i.cantidad,
      precioUnitario: i.precioUnitario
    })) ?? [{ productoId: '', descripcion: '', unidad: 'UND', cantidad: 1, precioUnitario: 0 }]
  );

  onMount(async () => {
    try {
      const [c, p, e] = await Promise.all([
        api<Cliente[]>('/clientes'),
        api<Producto[]>('/productos'),
        cotizacion ? Promise.resolve(null) : api<Empresa>('/empresa')
      ]);
      clientes = c;
      productos = p;
      if (e && !condiciones) condiciones = e.condicionesPorDefecto;
    } catch (err) {
      error = mensajeDe(err);
    } finally {
      cargando = false;
    }
  });

  function elegirProducto(f: Fila) {
    const p = productos.find((x) => x.id === f.productoId);
    if (p) {
      f.descripcion = p.descripcion;
      f.unidad = p.unidad;
      f.precioUnitario = p.precioUnitario;
    }
  }

  const r2 = (n: number) => Math.round((n + Number.EPSILON) * 100) / 100;

  const importes = $derived(filas.map((f) => r2((Number(f.cantidad) || 0) * (Number(f.precioUnitario) || 0))));
  const subtotal = $derived(r2(importes.reduce((a, b) => a + b, 0)));
  const descuento = $derived(r2((subtotal * (Number(descuentoPorcentaje) || 0)) / 100));
  const base = $derived(r2(subtotal - descuento));
  const igv = $derived(afectoIgv ? r2(base * 0.18) : 0);
  const total = $derived(r2(base + igv));

  async function guardar(e: SubmitEvent) {
    e.preventDefault();
    error = '';
    campos = {};
    guardando = true;
    const cuerpo = {
      clienteId,
      fecha: fechaCot,
      validezDias: Number(validezDias),
      afectoIgv,
      descuentoPorcentaje: Number(descuentoPorcentaje) || 0,
      condiciones,
      notas,
      items: filas.map((f) =>
        f.productoId
          ? { productoId: f.productoId, cantidad: Number(f.cantidad) }
          : { descripcion: f.descripcion, unidad: f.unidad, cantidad: Number(f.cantidad), precioUnitario: Number(f.precioUnitario) }
      )
    };
    try {
      const r = cotizacion
        ? await api<{ id: string }>(`/cotizaciones/${cotizacion.id}`, { metodo: 'PUT', cuerpo })
        : await api<{ id: string }>('/cotizaciones', { metodo: 'POST', cuerpo });
      goto(`/cotizaciones/${r.id}`);
    } catch (err) {
      error = mensajeDe(err);
      if (err instanceof ErrorApi) campos = err.campos;
    } finally {
      guardando = false;
    }
  }
</script>

{#if error}<div class="aviso">{error}</div>{/if}

{#if !cargando}
  <form onsubmit={guardar} class="editor">
    <article class="tarjeta">
      <h2>Datos generales</h2>
      <div class="fila-campos espacio">
        <label class="campo">
          <span>Cliente</span>
          <select bind:value={clienteId} required>
            <option value="" disabled>Elige un cliente</option>
            {#each clientes as c (c.id)}<option value={c.id}>{c.nombre}</option>{/each}
          </select>
          {#if campos.clienteId}<span class="error">{campos.clienteId}</span>{/if}
          {#if !clientes.length}<span class="nota"><a href="/clientes">Registra tu primer cliente →</a></span>{/if}
        </label>
        <label class="campo">
          <span>Fecha</span>
          <input type="date" bind:value={fechaCot} required />
        </label>
        <label class="campo">
          <span>Validez (días)</span>
          <input type="number" min="1" max="365" bind:value={validezDias} required />
          {#if campos.validezDias}<span class="error">{campos.validezDias}</span>{/if}
        </label>
        <label class="campo">
          <span>Descuento (%)</span>
          <input type="number" min="0" max="100" step="0.01" bind:value={descuentoPorcentaje} />
          {#if campos.descuentoPorcentaje}<span class="error">{campos.descuentoPorcentaje}</span>{/if}
        </label>
      </div>
      <label class="interruptor">
        <input type="checkbox" bind:checked={afectoIgv} />
        <span>Afecto a IGV (18%)</span>
      </label>
    </article>

    <article class="tarjeta">
      <div class="titulo-items">
        <h2>Ítems</h2>
        <span class="nota">Elige un producto del catálogo o escribe una línea libre.</span>
      </div>
      <div class="tabla-envoltura">
        <table class="tabla items">
          <thead>
            <tr>
              <th style="width: 34%">Producto o servicio</th>
              <th>Descripción</th>
              <th style="width: 84px">Und.</th>
              <th style="width: 100px" class="num">Cantidad</th>
              <th style="width: 120px" class="num">P. unit.</th>
              <th style="width: 120px" class="num">Importe</th>
              <th style="width: 44px"></th>
            </tr>
          </thead>
          <tbody>
            {#each filas as f, i (f)}
              <tr>
                <td>
                  <select class="entrada" bind:value={f.productoId} onchange={() => elegirProducto(f)} aria-label="Producto">
                    <option value="">Línea libre</option>
                    {#each productos as p (p.id)}<option value={p.id}>{p.codigo} · {p.descripcion}</option>{/each}
                  </select>
                </td>
                <td>
                  <input class="entrada" bind:value={f.descripcion} readonly={!!f.productoId} maxlength="250" aria-label="Descripción" />
                  {#if campos[`items[${i}].descripcion`]}<span class="error">{campos[`items[${i}].descripcion`]}</span>{/if}
                </td>
                <td><input class="entrada" bind:value={f.unidad} readonly={!!f.productoId} maxlength="10" aria-label="Unidad" /></td>
                <td>
                  <input class="entrada num" type="number" min="0.001" step="0.001" bind:value={f.cantidad} aria-label="Cantidad" />
                </td>
                <td>
                  <input
                    class="entrada num"
                    type="number"
                    min="0"
                    step="0.01"
                    bind:value={f.precioUnitario}
                    readonly={!!f.productoId}
                    title={f.productoId ? 'Precio del catálogo' : ''}
                    aria-label="Precio unitario"
                  />
                </td>
                <td class="num">{soles(importes[i])}</td>
                <td>
                  <button
                    type="button"
                    class="boton boton-icono chico"
                    disabled={filas.length === 1}
                    onclick={() => filas.splice(i, 1)}
                    aria-label="Quitar ítem"><Icono nombre="papelera" tam={16} /></button
                  >
                </td>
              </tr>
            {/each}
          </tbody>
        </table>
      </div>
      {#if campos.items}<p class="error">{campos.items}</p>{/if}
      <button
        type="button"
        class="boton chico agregar"
        onclick={() => filas.push({ productoId: '', descripcion: '', unidad: 'UND', cantidad: 1, precioUnitario: 0 })}
      >
        <Icono nombre="mas" tam={16} /> Agregar ítem
      </button>

      <div class="pie">
        <div class="textos">
          <label class="campo">
            <span>Condiciones</span>
            <textarea bind:value={condiciones} maxlength="1000"></textarea>
          </label>
          <label class="campo">
            <span>Notas</span>
            <textarea bind:value={notas} maxlength="1000"></textarea>
          </label>
        </div>
        <dl class="totales">
          <div><dt>Subtotal</dt><dd>{soles(subtotal)}</dd></div>
          {#if descuento > 0}<div><dt>Descuento</dt><dd>- {soles(descuento)}</dd></div>{/if}
          <div><dt>{afectoIgv ? 'IGV (18%)' : 'IGV (inafecto)'}</dt><dd>{soles(igv)}</dd></div>
          <div class="total"><dt>Total</dt><dd>{soles(total)}</dd></div>
          <p class="nota">Vista previa: el servidor confirma los montos al guardar.</p>
        </dl>
      </div>
    </article>

    <div class="acciones">
      <a class="boton" href={cotizacion ? `/cotizaciones/${cotizacion.id}` : '/cotizaciones'}>Cancelar</a>
      <button class="boton principal" disabled={guardando || !clienteId}>
        <Icono nombre="check" />
        {guardando ? 'Guardando…' : cotizacion ? 'Guardar cambios' : 'Crear cotización'}
      </button>
    </div>
  </form>
{/if}

<style>
  .editor {
    display: flex;
    flex-direction: column;
    gap: 20px;
  }
  .espacio {
    margin: 16px 0 12px;
  }
  .interruptor {
    display: inline-flex;
    gap: 10px;
    align-items: center;
    cursor: pointer;
  }
  .interruptor input {
    width: 18px;
    height: 18px;
    accent-color: var(--verde);
  }
  .titulo-items {
    display: flex;
    gap: 14px;
    align-items: baseline;
    margin-bottom: 8px;
    flex-wrap: wrap;
  }
  .items td {
    padding: 8px 6px;
    vertical-align: top;
  }
  .items td.num {
    padding-top: 18px;
  }
  .items .entrada {
    min-height: 38px;
    padding: 7px 10px;
  }
  .items .entrada[readonly] {
    background: var(--campo);
    color: var(--suave);
  }
  .error {
    color: var(--rojo);
    font-size: 12px;
  }
  .agregar {
    margin-top: 12px;
  }
  .pie {
    display: grid;
    grid-template-columns: 1fr 320px;
    gap: 28px;
    margin-top: 22px;
  }
  .textos {
    display: flex;
    flex-direction: column;
    gap: 12px;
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
  .totales .total {
    margin-top: 6px;
    padding: 12px 14px;
    border-radius: 10px;
    border: 1px solid var(--borde-verde);
    background: var(--confirmacion);
    color: var(--verde);
    font-weight: 700;
    font-size: 17px;
  }
  .totales .total dt {
    color: var(--verde);
  }
  .nota {
    color: var(--suave);
    font-size: 12px;
    margin: 0;
  }
  .acciones {
    display: flex;
    justify-content: flex-end;
    gap: 10px;
  }
  @media (max-width: 900px) {
    .pie {
      grid-template-columns: 1fr;
    }
  }
</style>
