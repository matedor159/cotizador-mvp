<script lang="ts">
  import { onMount } from 'svelte';
  import { api, ErrorApi, mensajeDe } from '$lib/api';
  import { cargarSesion } from '$lib/sesion.svelte';
  import type { Empresa } from '$lib/tipos';
  import Icono from '$lib/componentes/Icono.svelte';

  let form = $state<Empresa | null>(null);
  let campos = $state<Record<string, string>>({});
  let mensaje = $state('');
  let error = $state('');
  let guardando = $state(false);

  onMount(() => {
    api<Empresa>('/empresa').then((e) => (form = e)).catch((e) => (error = mensajeDe(e)));
  });

  async function guardar(e: SubmitEvent) {
    e.preventDefault();
    guardando = true;
    mensaje = error = '';
    campos = {};
    try {
      await api('/empresa', { metodo: 'PUT', cuerpo: form });
      mensaje = 'Datos guardados. Se usarán en tus próximos PDF.';
      cargarSesion();
    } catch (err) {
      error = mensajeDe(err);
      if (err instanceof ErrorApi) campos = err.campos;
    } finally {
      guardando = false;
    }
  }
</script>

<div class="cabecera">
  <div>
    <div class="ceja">Cotizador MVP · Sistema</div>
    <h1 class="titulo-pagina">Mi empresa</h1>
    <p class="subtitulo">Estos datos aparecen en el encabezado de cada cotización en PDF.</p>
  </div>
</div>

{#if error}<div class="aviso">{error}</div>{/if}
{#if mensaje}<div class="aviso ok">{mensaje}</div>{/if}

{#if form}
  <form class="tarjeta formulario" onsubmit={guardar}>
    <div class="fila-campos">
      <label class="campo"><span>Razón social</span><input bind:value={form.razonSocial} required maxlength="160" />
        {#if campos.razonSocial}<span class="error">{campos.razonSocial}</span>{/if}</label>
      <label class="campo"><span>RUC</span><input bind:value={form.ruc} inputmode="numeric" maxlength="11" />
        {#if campos.ruc}<span class="error">{campos.ruc}</span>{/if}</label>
    </div>
    <label class="campo"><span>Dirección</span><input bind:value={form.direccion} maxlength="250" /></label>
    <div class="fila-campos">
      <label class="campo"><span>Teléfono</span><input bind:value={form.telefono} maxlength="30" /></label>
      <label class="campo"><span>Correo</span><input type="email" bind:value={form.correo} maxlength="160" /></label>
      <label class="campo"><span>Serie de cotizaciones</span><input bind:value={form.serie} required maxlength="6" />
        {#if campos.serie}<span class="error">{campos.serie}</span>{/if}</label>
    </div>
    <label class="campo"><span>Condiciones por defecto</span>
      <textarea bind:value={form.condicionesPorDefecto} maxlength="1000"></textarea></label>
    <div class="acciones">
      <button class="boton principal" disabled={guardando}><Icono nombre="check" /> {guardando ? 'Guardando…' : 'Guardar datos'}</button>
    </div>
  </form>
{/if}

<style>
  .formulario {
    display: flex;
    flex-direction: column;
    gap: 16px;
    max-width: 900px;
  }
  .acciones {
    display: flex;
    justify-content: flex-end;
  }
  .aviso {
    margin-bottom: 16px;
    max-width: 900px;
  }
</style>
