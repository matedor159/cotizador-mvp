import type { Estado } from './formato';

export type Cliente = {
  id: string; nombre: string; documento: string; contacto: string; telefono: string; correo: string; direccion: string;
};

export type Producto = { id: string; codigo: string; descripcion: string; unidad: string; precioUnitario: number };

export type FilaCotizacion = { id: string; numero: string; fecha: string; cliente: string; estado: Estado; total: number };

export type ItemCotizacion = {
  orden: number; productoId: string | null; codigo: string; descripcion: string; unidad: string;
  cantidad: number; precioUnitario: number; importe: number;
};

export type CotizacionDetalle = {
  id: string; numero: string; fecha: string; validezDias: number; estado: Estado; afectoIgv: boolean;
  descuentoPorcentaje: number; subtotal: number; descuento: number; baseImponible: number; igv: number; total: number;
  condiciones: string; notas: string;
  cliente: { id: string; nombre: string; documento: string; contacto: string; correo: string; telefono: string };
  items: ItemCotizacion[];
};

export type Empresa = {
  razonSocial: string; ruc: string; direccion: string; telefono: string; correo: string; serie: string;
  condicionesPorDefecto: string;
};
