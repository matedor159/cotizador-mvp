<script lang="ts">
  import { onMount } from 'svelte';
  import { goto, afterNavigate } from '$app/navigation';
  import { page } from '$app/state';
  import Icono from '$lib/componentes/Icono.svelte';
  import { sesion, cargarSesion, cerrarSesion } from '$lib/sesion.svelte';
  import { tema, alternarTema } from '$lib/tema.svelte';

  let { children } = $props();

  type Enlace = { texto: string; href: string; icono: string };
  const secciones: { titulo: string; enlaces: Enlace[] }[] = [
    {
      titulo: 'General',
      enlaces: [
        { texto: 'Resumen', href: '/', icono: 'inicio' },
        { texto: 'Cotizaciones', href: '/cotizaciones', icono: 'documento' }
      ]
    },
    {
      titulo: 'Registros',
      enlaces: [
        { texto: 'Nueva cotización', href: '/cotizaciones/nueva', icono: 'mas' },
        { texto: 'Clientes', href: '/clientes', icono: 'usuarios' },
        { texto: 'Productos y servicios', href: '/productos', icono: 'caja' }
      ]
    },
    {
      titulo: 'Sistema',
      enlaces: [{ texto: 'Mi empresa', href: '/empresa', icono: 'empresa' }]
    }
  ];
  const todos = secciones.flatMap((s) => s.enlaces);

  let plegado = $state(false);
  let abiertoMovil = $state(false);
  let busqueda = $state('');
  let buscando = $state(false);
  let campoBusqueda: HTMLInputElement | undefined = $state();
  let ahora = $state(new Date());

  const coincidencias = $derived(
    busqueda.trim() ? todos.filter((e) => e.texto.toLowerCase().includes(busqueda.trim().toLowerCase())) : todos
  );

  const fechaTexto = $derived(
    ahora.toLocaleDateString('es-PE', { weekday: 'short', day: '2-digit', month: '2-digit', year: 'numeric' })
  );
  const horaTexto = $derived(ahora.toLocaleTimeString('es-PE', { hour: '2-digit', minute: '2-digit' }));

  function activo(href: string) {
    const ruta = page.url.pathname;
    if (href === '/') return ruta === '/';
    if (href === '/cotizaciones') return ruta.startsWith('/cotizaciones') && ruta !== '/cotizaciones/nueva';
    return ruta.startsWith(href);
  }

  function irA(href: string) {
    busqueda = '';
    buscando = false;
    campoBusqueda?.blur();
    goto(href);
  }

  async function salir() {
    await cerrarSesion();
    goto('/login');
  }

  function teclas(e: KeyboardEvent) {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
      e.preventDefault();
      campoBusqueda?.focus();
    }
  }

  afterNavigate(() => (abiertoMovil = false));

  onMount(() => {
    cargarSesion().then((u) => {
      if (!u) goto('/login');
    });
    const reloj = setInterval(() => (ahora = new Date()), 30_000);
    return () => clearInterval(reloj);
  });
</script>

<svelte:window onkeydown={teclas} />

{#if sesion.usuario}
  <div class="marco" class:plegado class:abierto-movil={abiertoMovil}>
    <aside class="lateral">
      <a class="logo" href="https://mvplabs.pe" target="_blank" rel="noopener noreferrer" aria-label="MVP Labs">
        <img src={tema.oscuro ? '/mvp-oscuro.png' : '/mvp-claro.png'} alt="MVP Labs" />
      </a>
      <div class="nombre-app">{plegado ? 'CM' : 'Cotizador MVP'}</div>
      <button class="boton plegar" onclick={() => (plegado = !plegado)} aria-label={plegado ? 'Desplegar menú' : 'Plegar menú'}>
        <Icono nombre={plegado ? 'derecha' : 'izquierda'} />
        {#if !plegado}<span>Plegar menú</span>{/if}
      </button>

      <nav>
        {#each secciones as s (s.titulo)}
          <div class="seccion">{plegado ? '·' : s.titulo}</div>
          {#each s.enlaces as e (e.href)}
            <a href={e.href} class="enlace" class:activo={activo(e.href)} title={e.texto}>
              <Icono nombre={e.icono} />
              <span>{e.texto}</span>
            </a>
          {/each}
        {/each}
        <button class="enlace" onclick={salir} title="Cerrar sesión">
          <Icono nombre="salir" />
          <span>Cerrar sesión</span>
        </button>
      </nav>

      <a class="firma" href="https://mvplabs.pe" target="_blank" rel="noopener noreferrer">
        <span>Desarrollado por</span>
        <img src={tema.oscuro ? '/mvp-oscuro.png' : '/mvp-claro.png'} alt="MVP Labs" />
      </a>
    </aside>

    <div class="cortina" onclick={() => (abiertoMovil = false)} aria-hidden="true"></div>

    <header class="superior">
      <button
        class="boton boton-icono"
        onclick={() => (window.innerWidth < 900 ? (abiertoMovil = !abiertoMovil) : (plegado = !plegado))}
        aria-label="Menú"
      >
        <Icono nombre="menu" />
      </button>

      <div class="buscador">
        <Icono nombre="buscar" tam={16} />
        <input
          bind:this={campoBusqueda}
          bind:value={busqueda}
          placeholder="Buscar sección o acción…"
          aria-label="Buscar sección o acción"
          onfocus={() => (buscando = true)}
          onblur={() => setTimeout(() => (buscando = false), 150)}
          onkeydown={(e) => {
            if (e.key === 'Enter' && coincidencias[0]) irA(coincidencias[0].href);
            if (e.key === 'Escape') campoBusqueda?.blur();
          }}
        />
        <kbd>Ctrl+K</kbd>
        {#if buscando && coincidencias.length}
          <ul class="sugerencias">
            {#each coincidencias as e (e.href)}
              <li><button onmousedown={() => irA(e.href)}><Icono nombre={e.icono} tam={16} /> {e.texto}</button></li>
            {/each}
          </ul>
        {/if}
      </div>

      <div class="derecha">
        <div class="reloj">
          <strong>{fechaTexto}</strong>
          <span>{horaTexto}</span>
        </div>
        <button class="boton" onclick={alternarTema}>{tema.oscuro ? 'Modo claro' : 'Modo oscuro'}</button>
        <div class="cuenta">
          <span class="avatar">{sesion.usuario.nombre.charAt(0).toUpperCase()}</span>
          <div>
            <strong>{sesion.usuario.nombre}</strong>
            <span>{sesion.usuario.empresa}</span>
          </div>
        </div>
      </div>
    </header>

    <main class="contenido">
      {@render children()}
    </main>
  </div>
{/if}

<style>
  .marco {
    --ancho-lateral: 276px;
    display: grid;
    grid-template-columns: var(--ancho-lateral) 1fr;
    grid-template-rows: 72px 1fr;
    min-height: 100vh;
  }

  .marco.plegado {
    --ancho-lateral: 76px;
  }

  .lateral {
    grid-row: 1 / 3;
    background: var(--barra);
    padding: 24px 14px 18px;
    display: flex;
    flex-direction: column;
    position: sticky;
    top: 0;
    height: 100vh;
    overflow-y: auto;
  }

  .logo {
    display: block;
    padding: 6px 10px 20px;
  }

  .logo img {
    width: 200px;
    max-width: 100%;
    display: block;
  }

  .plegado .logo img {
    width: 46px;
    object-fit: cover;
    object-position: left;
    height: 14px;
  }

  .nombre-app {
    text-align: center;
    font-weight: 700;
    font-size: 15px;
    margin-bottom: 14px;
  }

  .plegar {
    width: 100%;
    min-height: 34px;
    border-color: var(--oro);
    position: relative;
  }

  .plegar :global(svg) {
    position: absolute;
    left: 14px;
  }

  .plegado .plegar :global(svg) {
    position: static;
  }

  nav {
    display: flex;
    flex-direction: column;
    gap: 4px;
    margin-top: 22px;
    flex: 1;
  }

  .seccion {
    font-size: 11px;
    font-weight: 700;
    text-transform: uppercase;
    letter-spacing: 0.02em;
    padding: 10px 14px 6px;
  }

  .plegado .seccion {
    text-align: center;
  }

  .enlace {
    display: flex;
    align-items: center;
    gap: 14px;
    min-height: 42px;
    padding: 0 14px;
    border-radius: 10px;
    border: 1px solid transparent;
    background: none;
    text-decoration: none;
    font-size: 14px;
    cursor: pointer;
    text-align: left;
    width: 100%;
  }

  .enlace:hover {
    background: var(--activo);
  }

  .enlace.activo {
    background: var(--seleccion-oro);
    border-color: var(--borde-oro);
    color: var(--oro);
  }

  .plegado .enlace {
    justify-content: center;
    padding: 0;
  }

  .plegado .enlace span,
  .plegado .firma span {
    display: none;
  }

  .firma {
    display: flex;
    align-items: center;
    gap: 8px;
    font-size: 12px;
    text-decoration: none;
    padding: 16px 10px 0;
  }

  .firma img {
    width: 116px;
  }

  .plegado .firma img {
    width: 46px;
    height: 10px;
    object-fit: cover;
    object-position: left;
  }

  .superior {
    background: var(--barra);
    display: flex;
    align-items: center;
    gap: 10px;
    padding: 0 28px 0 20px;
    position: sticky;
    top: 0;
    z-index: 5;
  }

  .buscador {
    position: relative;
    display: flex;
    align-items: center;
    gap: 10px;
    height: 50px;
    width: 290px;
    padding: 0 14px;
    background: var(--panel);
    border: 1px solid var(--borde);
    border-radius: 9px;
    color: var(--suave);
  }

  .buscador input {
    border: none;
    outline: none;
    background: none;
    flex: 1;
    min-width: 0;
    color: var(--texto);
  }

  .buscador input::placeholder {
    color: var(--texto);
  }

  kbd {
    font-family: inherit;
    font-size: 13px;
    color: var(--texto);
  }

  .sugerencias {
    position: absolute;
    top: 56px;
    left: 0;
    right: 0;
    list-style: none;
    margin: 0;
    padding: 6px;
    background: var(--panel);
    border: 1px solid var(--borde);
    border-radius: 10px;
    z-index: 10;
  }

  .sugerencias button {
    display: flex;
    gap: 10px;
    align-items: center;
    width: 100%;
    padding: 9px 10px;
    border: none;
    background: none;
    border-radius: 8px;
    cursor: pointer;
    text-align: left;
  }

  .sugerencias button:hover {
    background: var(--seleccion-oro);
    color: var(--oro);
  }

  .derecha {
    margin-left: auto;
    display: flex;
    align-items: center;
    gap: 14px;
  }

  .reloj {
    display: flex;
    flex-direction: column;
    font-size: 12px;
    line-height: 1.25;
    margin-right: 22px;
  }

  .derecha .boton {
    height: 50px;
  }

  .cuenta {
    display: flex;
    align-items: center;
    gap: 12px;
    line-height: 1.25;
  }

  .cuenta div {
    display: flex;
    flex-direction: column;
    max-width: 170px;
  }

  .cuenta div span {
    font-size: 13px;
    font-weight: 600;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .avatar {
    width: 42px;
    height: 42px;
    border-radius: 50%;
    display: grid;
    place-items: center;
    background: var(--panel);
    border: 1px solid var(--borde);
    font-weight: 700;
  }

  .contenido {
    padding: 26px 36px 48px;
    min-width: 0;
  }

  .cortina {
    display: none;
  }

  @media (max-width: 1100px) {
    .reloj,
    .cuenta div {
      display: none;
    }
  }

  @media (max-width: 900px) {
    .marco,
    .marco.plegado {
      grid-template-columns: 1fr;
    }

    .lateral {
      position: fixed;
      left: 0;
      top: 0;
      width: 276px;
      z-index: 20;
      transform: translateX(-100%);
      transition: transform 0.2s;
    }

    .abierto-movil .lateral {
      transform: none;
    }

    .abierto-movil .cortina {
      display: block;
      position: fixed;
      inset: 0;
      background: rgba(0, 0, 0, 0.35);
      z-index: 15;
    }

    .buscador {
      width: auto;
      flex: 1;
    }

    .buscador kbd {
      display: none;
    }

    .contenido {
      padding: 22px 16px 40px;
    }
  }
</style>
