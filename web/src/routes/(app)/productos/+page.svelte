<script lang="ts">
  import { untrack } from 'svelte';
  import { api, ErrorApi, mensajeDe } from '$lib/api';
  import { soles } from '$lib/formato';
  import type { Producto } from '$lib/tipos';
  import Icono from '$lib/componentes/Icono.svelte';
  import Modal from '$lib/componentes/Modal.svelte';

  const vacio = { codigo: '', descripcion: '', unidad: 'UND', precioUnitario: 0 };

  let lista = $state<Producto[]>([]);
  let q = $state('');
  let error = $state('');
  let abierto = $state(false);
  let editandoId = $state<string | null>(null);
  let form = $state({ ...vacio });
  let campos = $state<Record<string, string>>({});
  let errorForm = $state('');
  let guardando = $state(false);
  let espera: ReturnType<typeof setTimeout>;

  function cargar() {
    api<Producto[]>(`/productos${q.trim() ? `?q=${encodeURIComponent(q.trim())}` : ''}`)
      .then((r) => ((lista = r), (error = '')))
      .catch((e) => (error = mensajeDe(e)));
  }
  $effect(() => untrack(cargar));

  function abrir(p?: Producto) {
    editandoId = p?.id ?? null;
    form = p ? { codigo: p.codigo, descripcion: p.descripcion, unidad: p.unidad, precioUnitario: p.precioUnitario } : { ...vacio };
    campos = {};
    errorForm = '';
    abierto = true;
  }

  async function guardar(e: SubmitEvent) {
    e.preventDefault();
    guardando = true;
    const cuerpo = { ...form, precioUnitario: Number(form.precioUnitario) };
    try {
      if (editandoId) await api(`/productos/${editandoId}`, { metodo: 'PUT', cuerpo });
      else await api('/productos', { metodo: 'POST', cuerpo });
      abierto = false;
      cargar();
    } catch (err) {
      errorForm = mensajeDe(err);
      if (err instanceof ErrorApi) campos = err.campos;
    } finally {
      guardando = false;
    }
  }

  async function eliminar(p: Producto) {
    if (!confirm(`¿Eliminar ${p.codigo} · ${p.descripcion}? Las cotizaciones ya emitidas no cambian.`)) return;
    try {
      await api(`/productos/${p.id}`, { metodo: 'DELETE' });
      cargar();
    } catch (err) {
      error = mensajeDe(err);
    }
  }
</script>

<div class="cabecera">
  <div>
    <div class="ceja">Cotizador MVP · Registros</div>
    <h1 class="titulo-pagina">Productos y servicios</h1>
    <p class="subtitulo">Tu catálogo con precios sin IGV. Las cotizaciones toman el precio desde aquí.</p>
  </div>
  <button class="boton principal" onclick={() => abrir()}><Icono nombre="mas" /> Nuevo producto</button>
</div>

<div class="barra-herramientas">
  <input
    class="entrada"
    placeholder="Buscar por código o descripción"
    bind:value={q}
    oninput={() => (clearTimeout(espera), (espera = setTimeout(cargar, 300)))}
    aria-label="Buscar productos"
  />
</div>

{#if error}<div class="aviso">{error}</div>{/if}

<article class="tarjeta">
  {#if lista.length}
    <div class="tabla-envoltura">
      <table class="tabla">
        <thead><tr><th>Código</th><th>Descripción</th><th>Unidad</th><th class="num">Precio sin IGV</th><th></th></tr></thead>
        <tbody>
          {#each lista as p (p.id)}
            <tr>
              <td><strong>{p.codigo}</strong></td>
              <td>{p.descripcion}</td>
              <td>{p.unidad}</td>
              <td class="num">{soles(p.precioUnitario)}</td>
              <td class="acciones-fila">
                <button class="boton chico" onclick={() => abrir(p)}><Icono nombre="editar" tam={16} /> Editar</button>
                <button class="boton chico peligro" onclick={() => eliminar(p)} aria-label="Eliminar {p.codigo}">
                  <Icono nombre="papelera" tam={16} />
                </button>
              </td>
            </tr>
          {/each}
        </tbody>
      </table>
    </div>
  {:else}
    <p class="vacio">Tu catálogo está vacío. Agrega productos o servicios para cotizar más rápido.</p>
  {/if}
</article>

<Modal bind:abierto titulo={editandoId ? 'Editar producto' : 'Nuevo producto'}>
  <form onsubmit={guardar} class="formulario">
    {#if errorForm}<div class="aviso">{errorForm}</div>{/if}
    <div class="fila-campos">
      <label class="campo"><span>Código</span><input bind:value={form.codigo} required maxlength="30" />
        {#if campos.codigo}<span class="error">{campos.codigo}</span>{/if}</label>
      <label class="campo"><span>Unidad</span><input bind:value={form.unidad} required maxlength="10" /></label>
    </div>
    <label class="campo"><span>Descripción</span><input bind:value={form.descripcion} required maxlength="250" />
      {#if campos.descripcion}<span class="error">{campos.descripcion}</span>{/if}</label>
    <label class="campo"><span>Precio unitario sin IGV (S/)</span>
      <input type="number" min="0" step="0.01" bind:value={form.precioUnitario} required />
      {#if campos.precioUnitario}<span class="error">{campos.precioUnitario}</span>{/if}</label>
    <div class="acciones">
      <button type="button" class="boton" onclick={() => (abierto = false)}>Cancelar</button>
      <button class="boton principal" disabled={guardando}><Icono nombre="check" /> Guardar</button>
    </div>
  </form>
</Modal>

<style>
  .formulario {
    display: flex;
    flex-direction: column;
    gap: 14px;
  }
  .acciones {
    display: flex;
    justify-content: flex-end;
    gap: 10px;
    margin-top: 6px;
  }
  .acciones-fila {
    text-align: right;
    white-space: nowrap;
  }
  .acciones-fila .boton + .boton {
    margin-left: 6px;
  }
</style>
