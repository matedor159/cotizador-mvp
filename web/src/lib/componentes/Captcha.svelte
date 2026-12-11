<script lang="ts">
  import { onMount } from 'svelte';

  let { claveSitio, token = $bindable('') }: { claveSitio: string; token?: string } = $props();
  let contenedor: HTMLDivElement | undefined = $state();

  type Turnstile = { render: (el: HTMLElement, o: Record<string, unknown>) => string };

  onMount(() => {
    if (!claveSitio) return;
    const dibujar = () =>
      (window as unknown as { turnstile: Turnstile }).turnstile.render(contenedor!, {
        sitekey: claveSitio,
        language: 'es',
        callback: (t: string) => (token = t),
        'expired-callback': () => (token = '')
      });
    if ((window as unknown as { turnstile?: Turnstile }).turnstile) return void dibujar();
    const script = document.createElement('script');
    script.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit';
    script.async = true;
    script.onload = dibujar;
    document.head.appendChild(script);
  });
</script>

{#if claveSitio}<div bind:this={contenedor}></div>{/if}
