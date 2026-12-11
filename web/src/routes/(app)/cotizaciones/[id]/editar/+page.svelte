<script lang="ts">
  import { page } from '$app/state';
  import { api, mensajeDe } from '$lib/api';
  import type { CotizacionDetalle } from '$lib/tipos';
  import EditorCotizacion from '$lib/componentes/EditorCotizacion.svelte';

  let cotizacion = $state<CotizacionDetalle | null>(null);
  let error = $state('');

  $effect(() => {
    api<CotizacionDetalle>(`/cotizaciones/${page.params.id}`)
      .then((c) => (cotizacion = c))
      .catch((e) => (error = mensajeDe(e)));
  });
</script>

<div class="cabecera">
  <div>
    <div class="ceja">Cotizador MVP · Cotizaciones</div>
    <h1 class="titulo-pagina">Editar {cotizacion?.numero ?? ''}</h1>
    <p class="subtitulo">Los cambios recalculan los totales y conservan el número.</p>
  </div>
</div>

{#if error}<div class="aviso">{error}</div>{/if}
{#if cotizacion}
  {#key cotizacion.id}<EditorCotizacion {cotizacion} />{/key}
{/if}
