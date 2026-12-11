namespace Cotizador.Api.Datos;

public class Usuario
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Correo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string HashClave { get; set; } = "";
    public int IntentosFallidos { get; set; }
    public DateTimeOffset? BloqueadoHasta { get; set; }
    public DateTimeOffset CreadoEn { get; set; } = DateTimeOffset.UtcNow;
    public Empresa? Empresa { get; set; }
}

public class Empresa
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UsuarioId { get; set; }
    public string RazonSocial { get; set; } = "Mi empresa";
    public string Ruc { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Serie { get; set; } = "COT";
    public int SiguienteNumero { get; set; } = 1;
    public string CondicionesPorDefecto { get; set; } = "Precios expresados en soles. Validez según lo indicado.";
}

public class Cliente
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UsuarioId { get; set; }
    public string Nombre { get; set; } = "";
    public string Documento { get; set; } = "";   // RUC o DNI
    public string Contacto { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Direccion { get; set; } = "";
    public DateTimeOffset CreadoEn { get; set; } = DateTimeOffset.UtcNow;
}

public class Producto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UsuarioId { get; set; }
    public string Codigo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Unidad { get; set; } = "UND";
    public decimal PrecioUnitario { get; set; }   // sin IGV
    public bool Activo { get; set; } = true;
}

public enum EstadoCotizacion { Borrador = 0, Enviada = 1, Aceptada = 2, Rechazada = 3 }

public class Cotizacion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UsuarioId { get; set; }
    public string Numero { get; set; } = "";
    public Guid ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public DateOnly Fecha { get; set; }
    public int ValidezDias { get; set; } = 15;
    public EstadoCotizacion Estado { get; set; } = EstadoCotizacion.Borrador;
    public bool AfectoIgv { get; set; } = true;
    public decimal DescuentoPorcentaje { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Descuento { get; set; }
    public decimal BaseImponible { get; set; }
    public decimal Igv { get; set; }
    public decimal Total { get; set; }
    public string Condiciones { get; set; } = "";
    public string Notas { get; set; } = "";
    public DateTimeOffset CreadoEn { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ActualizadoEn { get; set; } = DateTimeOffset.UtcNow;
    public List<ItemCotizacion> Items { get; set; } = new();
}

public class ItemCotizacion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CotizacionId { get; set; }
    public int Orden { get; set; }
    public Guid? ProductoId { get; set; }
    public string Codigo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Unidad { get; set; } = "UND";
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Importe { get; set; }
}

public class RegistroAuditoria
{
    public long Id { get; set; }
    public Guid? UsuarioId { get; set; }
    public string Evento { get; set; } = "";
    public string Detalle { get; set; } = "";
    public string Ip { get; set; } = "";
    public DateTimeOffset Fecha { get; set; } = DateTimeOffset.UtcNow;
}
