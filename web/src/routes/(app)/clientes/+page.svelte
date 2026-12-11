<script lang="ts">
  import { untrack } from 'svelte';
  import { api, ErrorApi, mensajeDe } from '$lib/api';
  import type { Cliente } from '$lib/tipos';
  import Icono from '$lib/componentes/Icono.svelte';
  import Modal from '$lib/componentes/Modal.svelte';

  const vacio = { nombre: '', documento: '', contacto: '', telefono: '', correo: '', direccion: '' };

  let lista = $state<Cliente[]>([]);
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
    api<Cliente[]>(`/clientes${q.trim() ? `?q=${encodeURIComponent(q.trim())}` : ''}`)
      .then((r) => ((lista = r), (error = '')))
      .catch((e) => (error = mensajeDe(e)));
  }
  $effect(() => untrack(cargar));

  function abrir(c?: Cliente) {
    editandoId = c?.id ?? null;
    form = c
      ? { nombre: c.nombre, documento: c.documento, contacto: c.contacto, telefono: c.telefono, correo: c.correo, direccion: c.direccion }
      : { ...vacio };
    campos = {};
    errorForm = '';
    abierto = true;
  }

  async function guardar(e: SubmitEvent) {
    e.preventDefault();
    guardando = true;
    try {
      if (editandoId) await api(`/clientes/${editandoId}`, { metodo: 'PUT', cuerpo: form });
      else await api('/clientes', { metodo: 'POST', cuerpo: form });
      abierto = false;
      cargar();
    } catch (err) {
      errorForm = mensajeDe(err);
      if (err instanceof ErrorApi) campos = err.campos;
    } finally {
      guardando = false;
    }
  }

  async function eliminar(c: Cliente) {
    if (!confirm(`¿Eliminar a ${c.nombre}?`)) return;
    try {
      await api(`/clientes/${c.id}`, { metodo: 'DELETE' });
      cargar();
    } catch (err) {
      error = mensajeDe(err);
    }
  }
</script>

<div class="cabecera">
  <div>
    <div class="ceja">Cotizador MVP · Registros</div>
    <h1 class="titulo-pagina">Clientes</h1>
    <p class="subtitulo">Empresas y personas a las que cotizas.</p>
  </div>
  <button class="boton principal" onclick={() => abrir()}><Icono nombre="mas" /> Nuevo cliente</button>
</div>

<div class="barra-herramientas">
  <input
    class="entrada"
    placeholder="Buscar por nombre, RUC o DNI"
    bind:value={q}
    oninput={() => (clearTimeout(espera), (espera = setTimeout(cargar, 300)))}
    aria-label="Buscar clientes"
  />
</div>

{#if error}<div class="aviso">{error}</div>{/if}

<article class="tarjeta">
  {#if lista.length}
    <div class="tabla-envoltura">
      <table class="tabla">
        <thead><tr><th>Cliente</th><th>RUC / DNI</th><th>Contacto</th><th>Teléfono</th><th>Correo</th><th></th></tr></thead>
        <tbody>
          {#each lista as c (c.id)}
            <tr>
              <td><strong>{c.nombre}</strong></td>
              <td>{c.documento}</td>
              <td>{c.contacto}</td>
              <td>{c.telefono}</td>
              <td>{c.correo}</td>
              <td class="acciones-fila">
                <button class="boton chico" onclick={() => abrir(c)}><Icono nombre="editar" tam={16} /> Editar</button>
                <button class="boton chico peligro" onclick={() => eliminar(c)} aria-label="Eliminar {c.nombre}">
                  <Icono nombre="papelera" tam={16} />
                </button>
              </td>
            </tr>
          {/each}
        </tbody>
      </table>
    </div>
  {:else}
    <p class="vacio">Todavía no hay clientes. Registra el primero para empezar a cotizar.</p>
  {/if}
</article>

<Modal bind:abierto titulo={editandoId ? 'Editar cliente' : 'Nuevo cliente'}>
  <form onsubmit={guardar} class="formulario">
    {#if errorForm}<div class="aviso">{errorForm}</div>{/if}
    <label class="campo"><span>Razón social o nombre</span><input bind:value={form.nombre} required maxlength="160" />
      {#if campos.nombre}<span class="error">{campos.nombre}</span>{/if}</label>
    <div class="fila-campos">
      <label class="campo"><span>RUC o DNI</span><input bind:value={form.documento} inputmode="numeric" maxlength="11" />
        {#if campos.documento}<span class="error">{campos.documento}</span>{/if}</label>
      <label class="campo"><span>Contacto</span><input bind:value={form.contacto} maxlength="120" /></label>
    </div>
    <div class="fila-campos">
      <label class="campo"><span>Teléfono</span><input bind:value={form.telefono} maxlength="30" /></label>
      <label class="campo"><span>Correo</span><input type="email" bind:value={form.correo} maxlength="160" /></label>
    </div>
    <label class="campo"><span>Dirección</span><input bind:value={form.direccion} maxlength="250" /></label>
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
