<script lang="ts">
  import { onMount } from 'svelte';
  import { goto } from '$app/navigation';
  import { api, ErrorApi, mensajeDe } from '$lib/api';
  import { configPublica, type ConfigPublica } from '$lib/api';
  import MarcoAcceso from '$lib/componentes/MarcoAcceso.svelte';
  import Captcha from '$lib/componentes/Captcha.svelte';
  import Icono from '$lib/componentes/Icono.svelte';

  let nombre = $state('');
  let correo = $state('');
  let clave = $state('');
  let confirmar = $state('');
  let token = $state('');
  let error = $state('');
  let campos = $state<Record<string, string>>({});
  let enviando = $state(false);
  let config = $state<ConfigPublica | null>(null);

  onMount(async () => {
    config = await configPublica();
  });

  async function crear(e: SubmitEvent) {
    e.preventDefault();
    error = '';
    campos = {};
    if (clave !== confirmar) {
      campos = { confirmar: 'Las contraseñas no coinciden.' };
      return;
    }
    enviando = true;
    try {
      await api('/auth/registro', { metodo: 'POST', cuerpo: { nombre, correo, clave, tokenCaptcha: token || null }, redirigir: false });
      goto('/empresa');
    } catch (err) {
      error = mensajeDe(err);
      if (err instanceof ErrorApi) campos = err.campos;
    } finally {
      enviando = false;
    }
  }
</script>

<MarcoAcceso>
  <h2 class="titulo">Crear cuenta</h2>
  {#if config && !config.registroHabilitado}
    <p class="ayuda">El registro está desactivado en esta instalación. <a href="/login">Volver a iniciar sesión</a></p>
  {:else}
    <p class="ayuda">Gratis. Tus datos solo los ves tú.</p>
    {#if error}<div class="aviso" role="alert">{error}</div>{/if}
    <form onsubmit={crear} class="campos">
      <label class="campo"><span>Tu nombre</span><input bind:value={nombre} autocomplete="name" required maxlength="80" />
        {#if campos.nombre}<span class="error">{campos.nombre}</span>{/if}</label>
      <label class="campo"><span>Correo</span><input type="email" bind:value={correo} autocomplete="email" required />
        {#if campos.correo}<span class="error">{campos.correo}</span>{/if}</label>
      <label class="campo"><span>Contraseña (mínimo 8 caracteres)</span>
        <input type="password" bind:value={clave} autocomplete="new-password" minlength="8" maxlength="128" required />
        {#if campos.clave}<span class="error">{campos.clave}</span>{/if}</label>
      <label class="campo"><span>Repite la contraseña</span>
        <input type="password" bind:value={confirmar} autocomplete="new-password" required />
        {#if campos.confirmar}<span class="error">{campos.confirmar}</span>{/if}</label>
      {#if config}<Captcha claveSitio={config.turnstileSiteKey} bind:token />{/if}
      <button class="boton principal enviar" disabled={enviando}>
        <Icono nombre="check" /> {enviando ? 'Creando…' : 'Crear cuenta'}
      </button>
    </form>
    <p class="ayuda">¿Ya tienes cuenta? <a href="/login">Inicia sesión</a></p>
  {/if}
</MarcoAcceso>

<style>
  .titulo {
    font-size: 28px;
  }
  .ayuda {
    color: #4e5b72;
    margin: 0;
  }
  .campos {
    display: flex;
    flex-direction: column;
    gap: 14px;
  }
  .error {
    color: #9b273b;
    font-size: 12px;
  }
  .enviar {
    margin-top: 10px;
    min-height: 44px;
    background: #e1f4eb;
    border-color: #17684c;
    color: #17684c;
  }
  .aviso {
    background: #fdebef;
    border-color: #e6b7c2;
    color: #9b273b;
  }
</style>
