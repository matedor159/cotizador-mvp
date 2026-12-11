<script lang="ts">
  import type { Snippet } from 'svelte';
  let { children }: { children: Snippet } = $props();
</script>

<div class="acceso">
  <aside class="portada">
    <img src="/mvp-oscuro.png" alt="MVP Labs" class="logo" />
    <div>
      <h1>Cotizador MVP</h1>
      <p>Crea cotizaciones con IGV, guarda tu catálogo y descarga PDF listos para enviar.</p>
    </div>
    <svg class="anillos" viewBox="0 0 400 400" aria-hidden="true">
      {#each [60, 95, 130, 165, 200] as r (r)}<circle cx="300" cy="300" {r} />{/each}
    </svg>
  </aside>
  <main class="formulario">
    <div class="caja">
      {@render children()}
      <a class="firma" href="https://mvplabs.pe" target="_blank" rel="noopener noreferrer">
        Desarrollado por <img src="/mvp-claro.png" alt="MVP Labs" />
      </a>
    </div>
  </main>
</div>

<style>
  .acceso {
    min-height: 100vh;
    display: grid;
    grid-template-columns: minmax(320px, 44%) 1fr;
  }
  .portada {
    position: relative;
    overflow: hidden;
    background: linear-gradient(180deg, #2b3548 0%, #1b2234 100%);
    color: #ffffff;
    padding: 56px 48px;
    display: flex;
    flex-direction: column;
    gap: 90px;
  }
  .logo {
    width: 200px;
  }
  h1 {
    font-size: 36px;
    margin-bottom: 70px;
  }
  .portada p {
    font-size: 16px;
    max-width: 320px;
    margin: 0;
    color: #eaeef8;
  }
  .anillos {
    position: absolute;
    right: -120px;
    bottom: -120px;
    width: 480px;
    height: 480px;
    pointer-events: none;
  }
  .anillos circle {
    fill: none;
    stroke: #d6a84b;
    stroke-opacity: 0.2;
    stroke-width: 2;
  }
  .formulario {
    background: #f6f3ea;
    color: #1c273c;
    display: grid;
    place-items: center;
    padding: 40px 24px;
  }
  .formulario :global(input) {
    background: #ffffff;
    border-color: #d7cfb9;
    color: #1c273c;
  }
  .caja {
    width: min(420px, 100%);
    display: flex;
    flex-direction: column;
    gap: 16px;
  }
  .firma {
    display: flex;
    align-items: center;
    gap: 10px;
    font-size: 13px;
    text-decoration: none;
    margin: 14px 0 0 12px;
  }
  .firma img {
    width: 128px;
  }
  @media (max-width: 800px) {
    .acceso {
      grid-template-columns: 1fr;
    }
    .portada {
      gap: 24px;
      padding: 32px 24px;
    }
    h1 {
      margin-bottom: 8px;
    }
    .anillos {
      display: none;
    }
  }
</style>
