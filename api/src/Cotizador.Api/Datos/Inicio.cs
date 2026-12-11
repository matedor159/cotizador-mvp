using Cotizador.Api.Dominio;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cotizador.Api.Datos;

public static class Inicio
{
    public static async Task PrepararBaseDeDatosAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var log = scope.ServiceProvider.GetRequiredService<ILogger<AppDb>>();

        for (var intento = 1; ; intento++)
        {
            try
            {
                // TODO: pasar a migraciones de EF Core antes del primer cambio de esquema.
                await db.Database.EnsureCreatedAsync();
                break;
            }
            catch (Exception ex) when (intento < 10)
            {
                log.LogWarning("Base de datos no disponible ({Intento}/10): {Mensaje}", intento, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }

        var correo = app.Configuration["Demo:Correo"];
        var clave = app.Configuration["Demo:Clave"];
        if (!string.IsNullOrWhiteSpace(correo) && !string.IsNullOrWhiteSpace(clave))
            await CrearDemoAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>(),
                correo.Trim().ToLowerInvariant(), clave, log);
    }

    static async Task CrearDemoAsync(AppDb db, IPasswordHasher<Usuario> hasher, string correo, string clave, ILogger log)
    {
        if (await db.Usuarios.AnyAsync(u => u.Correo == correo)) return;

        var u = new Usuario { Nombre = "Demo", Correo = correo };
        u.HashClave = hasher.HashPassword(u, clave);
        u.Empresa = new Empresa
        {
            UsuarioId = u.Id,
            RazonSocial = "Distribuidora Andina S.A.C.",
            Ruc = "20000000001",
            Direccion = "Av. Ejemplo 123, Lima",
            Telefono = "(01) 000 0000",
            Correo = "ventas@ejemplo.pe",
            CondicionesPorDefecto = "Precios en soles. Entrega en 3 a 5 días hábiles. Pago 50% adelantado y 50% contra entrega."
        };
        db.Usuarios.Add(u);

        var clientes = new[]
        {
            new Cliente { UsuarioId = u.Id, Nombre = "Constructora Los Andes S.A.C.", Documento = "20111111111", Contacto = "Rosa Quispe", Telefono = "999 111 222" },
            new Cliente { UsuarioId = u.Id, Nombre = "Clínica Veterinaria San Roque", Documento = "20222222222", Contacto = "Luis Paredes" },
            new Cliente { UsuarioId = u.Id, Nombre = "Bodega Don Lucho", Documento = "10333333331", Contacto = "Luis Mendoza" },
            new Cliente { UsuarioId = u.Id, Nombre = "Colegio Santa Rosa", Documento = "20444444444", Contacto = "Dirección" },
        };
        db.Clientes.AddRange(clientes);

        var productos = new[]
        {
            new Producto { UsuarioId = u.Id, Codigo = "PAP-A4", Descripcion = "Papel bond A4 80 g (millar)", Unidad = "PQT", PrecioUnitario = 22.90m },
            new Producto { UsuarioId = u.Id, Codigo = "TON-85A", Descripcion = "Tóner compatible 85A", Unidad = "UND", PrecioUnitario = 64.00m },
            new Producto { UsuarioId = u.Id, Codigo = "SIL-ERG", Descripcion = "Silla ergonómica de oficina", Unidad = "UND", PrecioUnitario = 389.00m },
            new Producto { UsuarioId = u.Id, Codigo = "ESC-120", Descripcion = "Escritorio melamina 120 cm", Unidad = "UND", PrecioUnitario = 459.00m },
            new Producto { UsuarioId = u.Id, Codigo = "INST-01", Descripcion = "Servicio de instalación y armado", Unidad = "SERV", PrecioUnitario = 150.00m },
            new Producto { UsuarioId = u.Id, Codigo = "CUA-100", Descripcion = "Cuaderno cuadriculado A4 100 hojas", Unidad = "UND", PrecioUnitario = 6.50m },
        };
        db.Productos.AddRange(productos);

        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        var plan = new (int cliente, int dias, EstadoCotizacion estado, (int prod, decimal cant)[] items)[]
        {
            (0, 26, EstadoCotizacion.Aceptada,  new (int, decimal)[] { (2, 12), (3, 6), (4, 1) }),
            (1, 21, EstadoCotizacion.Rechazada, new (int, decimal)[] { (1, 10), (0, 5) }),
            (3, 17, EstadoCotizacion.Aceptada,  new (int, decimal)[] { (5, 300), (0, 20) }),
            (2, 12, EstadoCotizacion.Enviada,   new (int, decimal)[] { (0, 4), (5, 48) }),
            (0, 8,  EstadoCotizacion.Aceptada,  new (int, decimal)[] { (3, 4), (4, 1) }),
            (1, 4,  EstadoCotizacion.Enviada,   new (int, decimal)[] { (2, 3), (1, 2) }),
            (3, 1,  EstadoCotizacion.Borrador,  new (int, decimal)[] { (5, 150), (1, 4) }),
        };

        var n = 1;
        foreach (var p in plan)
        {
            var items = p.items.Select((x, i) => new ItemCotizacion
            {
                Orden = i + 1, ProductoId = productos[x.prod].Id, Codigo = productos[x.prod].Codigo,
                Descripcion = productos[x.prod].Descripcion, Unidad = productos[x.prod].Unidad,
                Cantidad = x.cant, PrecioUnitario = productos[x.prod].PrecioUnitario
            }).ToList();
            var r = CalculoCotizacion.Calcular(items.Select(i => new CalculoCotizacion.Linea(i.Cantidad, i.PrecioUnitario)), 0, true);
            for (var i = 0; i < items.Count; i++) items[i].Importe = r.Importes[i];

            db.Cotizaciones.Add(new Cotizacion
            {
                UsuarioId = u.Id, Numero = Numeracion.Formatear("COT", n++), ClienteId = clientes[p.cliente].Id,
                Fecha = hoy.AddDays(-p.dias), Estado = p.estado, Items = items, Condiciones = u.Empresa.CondicionesPorDefecto,
                Subtotal = r.Subtotal, Descuento = r.Descuento, BaseImponible = r.BaseImponible, Igv = r.Igv, Total = r.Total
            });
        }
        u.Empresa.SiguienteNumero = n;

        await db.SaveChangesAsync();
        log.LogInformation("Cuenta de demostración creada para {Correo}", correo);
    }
}
