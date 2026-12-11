<script lang="ts">
  const rutas: Record<string, string> = {
    inicio: 'M3 11.5 12 4l9 7.5M5.5 9.5V20h5v-6h3v6h5V9.5',
    documento: 'M7 3h7l5 5v13H7zM14 3v5h5M10 13h6M10 17h6',
    mas: 'M12 5v14M5 12h14',
    usuarios: 'M9 11a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7zM3 20c.5-3.5 3-5.5 6-5.5s5.5 2 6 5.5M16 4.5a3.5 3.5 0 0 1 0 6.5M18 14.8c1.8.7 2.8 2.5 3 5.2',
    caja: 'M3.5 7.5 12 3l8.5 4.5v9L12 21l-8.5-4.5zM3.5 7.5 12 12l8.5-4.5M12 12v9',
    empresa: 'M4 21V5l8-2v18M12 8h8v13M4 21h17M7 8h2M7 12h2M7 16h2M15 12h2M15 16h2',
    salir: 'M14 4h5v16h-5M10 8l-4 4 4 4M6 12h10',
    menu: 'M4 7h16M4 12h16M4 17h16',
    buscar: 'M10.5 17a6.5 6.5 0 1 0 0-13 6.5 6.5 0 0 0 0 13zM15.5 15.5 20 20',
    izquierda: 'M14.5 5 7.5 12l7 7',
    derecha: 'M9.5 5l7 7-7 7',
    descargar: 'M12 4v11M7.5 10.5 12 15l4.5-4.5M5 20h14',
    editar: 'M4 20h4L19 9l-4-4L4 16zM13.5 6.5l4 4',
    copiar: 'M8 8h11v12H8zM5 16V4h11',
    papelera: 'M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3',
    check: 'M5 12.5 10 17l9-10',
    moneda: 'M4 7h16v10H4zM12 14.5a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5zM7 10v4M17 10v4',
    porcentaje: 'M6 18 18 6M7.5 9.5a2 2 0 1 0 0-4 2 2 0 0 0 0 4zM16.5 18.5a2 2 0 1 0 0-4 2 2 0 0 0 0 4z'
  };

  let { nombre, tam = 18 }: { nombre: string; tam?: number } = $props();
</script>

<svg
  width={tam}
  height={tam}
  viewBox="0 0 24 24"
  fill="none"
  stroke="currentColor"
  stroke-width="1.4"
  stroke-linecap="round"
  stroke-linejoin="round"
  aria-hidden="true"
>
  <path d={rutas[nombre] ?? ''} />
</svg>
