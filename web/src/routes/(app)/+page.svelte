<script lang="ts">
  import { goto } from '$app/navigation';
  import { api, mensajeDe } from '$lib/api';
  import { sesion } from '$lib/sesion.svelte';
  import { soles, fecha, ESTADOS, COLOR_ESTADO, PLURAL_ESTADO, type Estado } from '$lib/formato';
  import type { FilaCotizacion } from '$lib/tipos';
  import Icono from '$lib/componentes/Icono.svelte';
  import Barras from '$lib/componentes/Barras.svelte';
  import Dona from '$lib/componentes/Dona.svelte';

  type Resumen = {
    dias: number;
    desde: string;
    hasta: string;
    montoCotizado: number;
    montoAceptado: number;
    cotizaciones: number;
    tasaAceptacion: number;
    clientes: number;
    productos: number;
    porEstado: Record<Estado, number>;
    serie: { etiqueta: string; cotizado: number; aceptado: number }[];
    ultimas: FilaCotizacion[];
  };

  const periodos = [
    [7, '7 días'],
    [15, '15 días'],
    [30, '30 días'],
    [90, '90 días'],
    [180, '180 días'],
    [365, '1 año']
  ] as const;

  let dias = $state(30);
  let datos = $state<Resumen | null>(null);
  let error = $state('');

  $effect(() => {
    const d = dias;
    api<Resumen>(`/resumen?dias=${d}`)
      .then((r) => {
        datos = r;
        error = '';
      })
      .catch((e) => (error = mensajeDe(e)));
  });

  const kpis = $derived(
    datos
      ? [
          { icono: 'moneda', etiqueta: 'Monto cotizado', valor: soles(datos.montoCotizado), detalle: 'Total con IGV del período' },
          { icono: 'check', etiqueta: 'Monto aceptado', valor: soles(datos.montoAceptado), detalle: 'Cotizaciones ganadas' },
          { icono: 'documento', etiqueta: 'Cotizaciones', valor: `${datos.cotizaciones}`, detalle: 'Emitidas en el período' },
          { icono: 'porcentaje', etiqueta: 'Tasa de aceptación', valor: `${datos.tasaAceptacion}%`, detalle: 'Aceptadas sobre decididas' },
          { icono: 'usuarios', etiqueta: 'Clientes', valor: `${datos.clientes}`, detalle: 'Registrados en tu cartera' }
        ]
      : []
  );
</script>

<div class="cabecera">
  <div>
    <div class="ceja">Cotizador MVP · Panel de gestión</div>
    <h1 class="titulo-pagina">Bienvenido, {sesion.usuario?.nombre}</h1>
    {#if datos}<p class="subtitulo">Resumen del {fecha(datos.desde)} al {fecha(datos.hasta)}</p>{/if}
  </div>
  <div class="periodos" role="group" aria-label="Período">
    {#each periodos as [d, texto] (d)}
      <button class="periodo" class:activo={dias === d} onclick={() => (dias = d)}>{texto}</button>
    {/each}
  </div>
</div>

{#if error}<div class="aviso">{error}</div>{/if}

{#if datos}
  <section class="rejilla-kpi">
    {#each kpis as k (k.etiqueta)}
      <article class="tarjeta kpi">
        <span class="icono-caja"><Icono nombre={k.icono} /></span>
        <div>
          <div class="etiqueta">{k.etiqueta}</div>
          <div class="valor">{k.valor}</div>
          <div class="detalle">{k.detalle}</div>
        </div>
      </article>
    {/each}
  </section>

  <div class="chips">
    {#each ESTADOS as e (e)}
      <a class="chip" href="/cotizaciones?estado={e}">
        <span class="punto" style="background: {COLOR_ESTADO[e]}"></span>
        <span style={e === 'Rechazada' ? 'color: var(--rojo)' : ''}>{datos.porEstado[e] ?? 0}&nbsp;&nbsp;{PLURAL_ESTADO[e]}</span>
        <span class="flecha">›</span>
      </a>
    {/each}
  </div>

  <section class="graficos">
    <article class="tarjeta">
      <h2>Evolución del período</h2>
      <p class="nota">Montos cotizados y aceptados por {datos.dias <= 30 ? 'fecha' : 'mes'}</p>
      <Barras datos={datos.serie} />
    </article>
    <article class="tarjeta">
      <h2>Estado de las cotizaciones</h2>
      <p class="nota">Cotizaciones del período por estado</p>
      <Dona
        total={datos.cotizaciones}
        partes={ESTADOS.map((e) => ({ etiqueta: e, valor: datos!.porEstado[e] ?? 0, color: COLOR_ESTADO[e] }))}
      />
    </article>
  </section>

  <article class="tarjeta ultimas">
    <div class="encabezado-tarjeta">
      <div>
        <h2>Últimas cotizaciones</h2>
        <p class="nota">Las seis más recientes</p>
      </div>
      <a class="boton principal" href="/cotizaciones/nueva"><Icono nombre="mas" /> Nueva cotización</a>
    </div>
    {#if datos.ultimas.length}
      <div class="tabla-envoltura">
        <table class="tabla">
          <thead>
            <tr><th>Número</th><th>Fecha</th><th>Cliente</th><th>Estado</th><th class="num">Total</th></tr>
          </thead>
          <tbody>
            {#each datos.ultimas as c (c.id)}
              <tr class="clic" onclick={() => goto(`/cotizaciones/${c.id}`)}>
                <td><a href="/cotizaciones/{c.id}"><strong>{c.numero}</strong></a></td>
                <td>{fecha(c.fecha)}</td>
                <td>{c.cliente}</td>
                <td><span class="estado {c.estado}">{c.estado}</span></td>
                <td class="num">{soles(c.total)}</td>
              </tr>
            {/each}
          </tbody>
        </table>
      </div>
    {:else}
      <p class="vacio">Aún no tienes cotizaciones. Registra un cliente y crea la primera.</p>
    {/if}
  </article>
{/if}

<style>
  .graficos {
    display: grid;
    grid-template-columns: minmax(0, 7fr) minmax(0, 4fr);
    gap: 20px;
  }

  .graficos .tarjeta {
    min-height: 360px;
  }

  .ultimas {
    margin-top: 20px;
  }

  .encabezado-tarjeta {
    display: flex;
    justify-content: space-between;
    align-items: center;
    gap: 12px;
    margin-bottom: 12px;
  }

  .tabla a {
    text-decoration: none;
  }

  @media (max-width: 1100px) {
    .graficos {
      grid-template-columns: 1fr;
    }
  }
</style>
