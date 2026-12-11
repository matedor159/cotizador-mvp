<script lang="ts">
  import type { Snippet } from 'svelte';

  let { abierto = $bindable(false), titulo, children }: { abierto?: boolean; titulo: string; children: Snippet } = $props();
  let dialogo: HTMLDialogElement | undefined = $state();

  $effect(() => {
    if (!dialogo) return;
    if (abierto && !dialogo.open) dialogo.showModal();
    if (!abierto && dialogo.open) dialogo.close();
  });
</script>

<dialog bind:this={dialogo} onclose={() => (abierto = false)} aria-labelledby="titulo-modal">
  <h2 id="titulo-modal">{titulo}</h2>
  {@render children()}
</dialog>

<style>
  dialog {
    width: min(560px, calc(100vw - 32px));
    border: 1px solid var(--borde);
    border-radius: 14px;
    background: var(--fondo);
    color: var(--texto);
    padding: 22px 24px;
  }
  dialog::backdrop {
    background: rgba(16, 20, 33, 0.45);
  }
  h2 {
    font-size: 20px;
    margin-bottom: 16px;
  }
</style>
