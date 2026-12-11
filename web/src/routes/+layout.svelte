<script lang="ts">
  import '../app.css';
  import { aplicarTema } from '$lib/tema.svelte';

  let { children } = $props();
  aplicarTema();
</script>

{@render children()}
