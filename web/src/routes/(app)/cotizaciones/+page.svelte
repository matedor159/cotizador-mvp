<script lang="ts">
  import { untrack } from 'svelte';
  import { goto } from '$app/navigation';
  import { page } from '$app/state';
  import { api, mensajeDe } from '$lib/api';
  import { soles, fecha, ESTADOS, PLURAL_ESTADO } from '$lib/formato';
  import type { FilaCotizacion } from '$lib/tipos';
  import Icono from '$lib/componentes/Icono.svelte';

  type Pagina = { total: number; pagina: number; porPagina: number; filas: FilaCotizacion[] };

  let estado = $state(page.url.searchParams.get('estado') ?? '');
  let q = $state('');
  let pagina = $state(1);
  let datos = $state<Pagina | null>(null);
  let error = $state('');
  let espera: ReturnType<typeof setTimeout>;

  function cargar() {
    const p = new URLSearchParams({ pagina: String(pagina) });
    if (estado) p.set('estado', estado);
    if (q.trim()) p.set('q', q.trim());
    api<Pagina>(`/cotizaciones?${p}`)
      .then((r) => ((datos = r), (error = '')))
      .catch((e) => (error = mensajeDe(e)));
  }

  $effect(() => {
    void estado;
    void pagina;
    untrack(cargar);
  });

  function buscar() {
    clearTimeout(espera);
    espera = setTimeout(() => {
      pagina = 1;
      cargar();
    }, 300);
  }

  const paginas = $derived(datos ? Math.max(1, Math.ceil(datos.total / datos.porPagina)) : 1);
</script>

<div class="cabecera">
  <div>
    <div class="ceja">Cotizador MVP · Cotizaciones</div>
    <h1 class="titulo-pagina">Cotizaciones</h1>
    <p class="subtitulo">Busca, revisa y descarga tus cotizaciones en PDF.</p>
  </div>
  <a class="boton principal" href="/cotizaciones/nueva"><Icono nombre="mas" /> Nueva cotización</a>
</div>

<div class="barra-herramientas">
  <input class="entrada" placeholder="Buscar por número o cliente" bind:value={q} oninput={buscar} aria-label="Buscar" />
  <div class="periodos" role="group" aria-label="Filtrar por estado">
    <button class="periodo" class:activo={estado === ''} onclick={() => ((estado = ''), (pagina = 1))}>Todas</button>
    {#each ESTADOS as e (e)}
      <button class="periodo" class:activo={estado === e} onclick={() => ((estado = e), (pagina = 1))}>{PLURAL_ESTADO[e]}</button>
    {/each}
  </div>
</div>

{#if error}<div class="aviso">{error}</div>{/if}

<article class="tarjeta">
  {#if datos && datos.filas.length}
    <div class="tabla-envoltura">
      <table class="tabla">
        <thead>
          <tr><th>Número</th><th>Fecha</th><th>Cliente</th><th>Estado</th><th class="num">Total</th><th></th></tr>
        </thead>
        <tbody>
          {#each datos.filas as c (c.id)}
            <tr class="clic" onclick={() => goto(`/cotizaciones/${c.id}`)}>
              <td><strong>{c.numero}</strong></td>
              <td>{fecha(c.fecha)}</td>
              <td>{c.cliente}</td>
              <td><span class="estado {c.estado}">{c.estado}</span></td>
              <td class="num">{soles(c.total)}</td>
              <td class="num">
                <a
                  class="boton chico"
                  href="/api/cotizaciones/{c.id}/pdf"
                  target="_blank"
                  rel="noopener"
                  onclick={(e) => e.stopPropagation()}
                  title="Descargar PDF"><Icono nombre="descargar" tam={16} /> PDF</a
                >
              </td>
            </tr>
          {/each}
        </tbody>
      </table>
    </div>
    <div class="paginacion">
      <span>{datos.total} cotizaciones · página {datos.pagina} de {paginas}</span>
      <div>
        <button class="boton chico" disabled={pagina <= 1} onclick={() => pagina--}>Anterior</button>
        <button class="boton chico" disabled={pagina >= paginas} onclick={() => pagina++}>Siguiente</button>
      </div>
    </div>
  {:else if datos}
    <p class="vacio">No hay cotizaciones con estos filtros.</p>
  {/if}
</article>

<style>
  .paginacion {
    display: flex;
    justify-content: space-between;
    align-items: center;
    padding-top: 14px;
    color: var(--suave);
    font-size: 13px;
  }
  .paginacion div {
    display: flex;
    gap: 8px;
  }
</style>
