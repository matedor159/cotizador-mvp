<script lang="ts">
  import { onMount } from 'svelte';
  import { goto } from '$app/navigation';
  import { api, mensajeDe } from '$lib/api';
  import { configPublica, type ConfigPublica } from '$lib/api';
  import MarcoAcceso from '$lib/componentes/MarcoAcceso.svelte';
  import Captcha from '$lib/componentes/Captcha.svelte';
  import Icono from '$lib/componentes/Icono.svelte';

  let correo = $state('');
  let clave = $state('');
  let token = $state('');
  let error = $state('');
  let enviando = $state(false);
  let config = $state<ConfigPublica | null>(null);

  onMount(async () => {
    config = await configPublica();
  });

  async function entrar(e: SubmitEvent) {
    e.preventDefault();
    enviando = true;
    error = '';
    try {
      await api('/auth/login', { metodo: 'POST', cuerpo: { correo, clave, tokenCaptcha: token || null }, redirigir: false });
      goto('/');
    } catch (err) {
      error = mensajeDe(err);
      clave = '';
    } finally {
      enviando = false;
    }
  }
</script>

<MarcoAcceso>
  <h2 class="titulo">Iniciar sesión</h2>
  <p class="ayuda">Ingresa con tu cuenta para ver tus cotizaciones.</p>
  {#if error}<div class="aviso" role="alert">{error}</div>{/if}
  <form onsubmit={entrar} class="campos">
    <label class="campo"><span>Correo</span><input type="email" bind:value={correo} autocomplete="username" required /></label>
    <label class="campo">
      <span>Contraseña</span><input type="password" bind:value={clave} autocomplete="current-password" required />
    </label>
    {#if config}<Captcha claveSitio={config.turnstileSiteKey} bind:token />{/if}
    <button class="boton principal enviar" disabled={enviando}>
      <Icono nombre="check" /> {enviando ? 'Ingresando…' : 'Iniciar sesión'}
    </button>
  </form>
  {#if config?.registroHabilitado}
    <p class="ayuda">¿Primera vez? <a href="/registro">Crea una cuenta gratis</a></p>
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
    gap: 16px;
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
