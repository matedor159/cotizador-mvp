using System.Security.Claims;
using Cotizador.Api.Datos;
using Cotizador.Api.Dominio;
using Cotizador.Api.Pdf;
using Cotizador.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Cotizador.Api.Endpoints;

public static class CotizacionEndpoints
{
    const int MaxItems = 100;
    const decimal MaxMonto = 999_999_999_999.99m;

    public record ItemDto(Guid? ProductoId, string? Descripcion, string? Unidad, decimal Cantidad, decimal? PrecioUnitario);
    public record CotizacionDto(Guid ClienteId, DateOnly? Fecha, int ValidezDias, bool AfectoIgv,
        decimal DescuentoPorcentaje, string? Condiciones, string? Notas, List<ItemDto> Items);
    public record EstadoDto(EstadoCotizacion Estado);

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/cotizaciones");

        g.MapGet("/", async (string? q, EstadoCotizacion? estado, int? pagina, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var uid = user.UsuarioId();
            var consulta = db.Cotizaciones.AsNoTracking().Where(c => c.UsuarioId == uid);
            if (estado is not null) consulta = consulta.Where(c => c.Estado == estado);
            if (!string.IsNullOrWhiteSpace(q) && q.Length <= 100)
            {
                var patron = $"%{CatalogoEndpoints.EscaparLike(q.Trim())}%";
                consulta = consulta.Where(c => EF.Functions.ILike(c.Numero, patron, "\\") || EF.Functions.ILike(c.Cliente!.Nombre, patron, "\\"));
            }
            var total = await consulta.CountAsync(ct);
            var p = Math.Clamp(pagina ?? 1, 1, 10_000);
            var filas = await consulta
                .OrderByDescending(c => c.Fecha).ThenByDescending(c => c.Numero)
                .Skip((p - 1) * 20).Take(20)
                .Select(c => new { c.Id, c.Numero, c.Fecha, cliente = c.Cliente!.Nombre, c.Estado, c.Total })
                .ToListAsync(ct);
            return Results.Ok(new { total, pagina = p, porPagina = 20, filas });
        });

        g.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var c = await Buscar(db, id, user.UsuarioId(), ct, sinSeguimiento: true);
            return c is null ? Results.NotFound() : Results.Ok(Detalle(c));
        });

        g.MapPost("/", async (CotizacionDto dto, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var uid = user.UsuarioId();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = new Cotizacion { UsuarioId = uid };
            if (await Aplicar(dto, c, uid, db, ct) is { } error) return error;
            c.Numero = await Numeracion.ReservarAsync(db, uid, ct);
            db.Cotizaciones.Add(c);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Created($"/api/cotizaciones/{c.Id}", new { c.Id, c.Numero });
        });

        g.MapPut("/{id:guid}", async (Guid id, CotizacionDto dto, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var uid = user.UsuarioId();
            var c = await Buscar(db, id, uid, ct);
            if (c is null) return Results.NotFound();
            if (c.Estado is EstadoCotizacion.Aceptada or EstadoCotizacion.Rechazada)
                return Results.Problem("Una cotización aceptada o rechazada ya no se edita. Duplícala para crear una nueva versión.", statusCode: 409);
            db.ItemsCotizacion.RemoveRange(c.Items);
            c.Items = new();
            if (await Aplicar(dto, c, uid, db, ct) is { } error) return error;
            c.ActualizadoEn = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { c.Id, c.Numero });
        });

        g.MapPatch("/{id:guid}/estado", async (Guid id, EstadoDto dto, ClaimsPrincipal user, HttpContext http,
            AppDb db, Auditoria auditoria, CancellationToken ct) =>
        {
            if (!Enum.IsDefined(dto.Estado)) return Results.BadRequest();
            var c = await Buscar(db, id, user.UsuarioId(), ct);
            if (c is null) return Results.NotFound();
            var anterior = c.Estado;
            c.Estado = dto.Estado;
            c.ActualizadoEn = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            await auditoria.RegistrarAsync(http, "cotizacion_estado", $"{c.Numero}: {anterior} -> {c.Estado}");
            return Results.NoContent();
        });

        g.MapPost("/{id:guid}/duplicar", async (Guid id, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var uid = user.UsuarioId();
            var origen = await Buscar(db, id, uid, ct, sinSeguimiento: true);
            if (origen is null) return Results.NotFound();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var copia = new Cotizacion
            {
                UsuarioId = uid,
                ClienteId = origen.ClienteId,
                Fecha = HoyLima(),
                ValidezDias = origen.ValidezDias,
                AfectoIgv = origen.AfectoIgv,
                DescuentoPorcentaje = origen.DescuentoPorcentaje,
                Subtotal = origen.Subtotal, Descuento = origen.Descuento, BaseImponible = origen.BaseImponible,
                Igv = origen.Igv, Total = origen.Total,
                Condiciones = origen.Condiciones,
                Notas = origen.Notas,
                Items = origen.Items.Select(i => new ItemCotizacion
                {
                    Orden = i.Orden, ProductoId = i.ProductoId, Codigo = i.Codigo, Descripcion = i.Descripcion,
                    Unidad = i.Unidad, Cantidad = i.Cantidad, PrecioUnitario = i.PrecioUnitario, Importe = i.Importe
                }).ToList()
            };
            copia.Numero = await Numeracion.ReservarAsync(db, uid, ct);
            db.Cotizaciones.Add(copia);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Created($"/api/cotizaciones/{copia.Id}", new { copia.Id, copia.Numero });
        });

        g.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, HttpContext http, AppDb db, Auditoria auditoria, CancellationToken ct) =>
        {
            var c = await Buscar(db, id, user.UsuarioId(), ct);
            if (c is null) return Results.NotFound();
            if (c.Estado != EstadoCotizacion.Borrador)
                return Results.Problem("Solo se eliminan borradores. Marca la cotización como rechazada si ya no aplica.", statusCode: 409);
            db.Cotizaciones.Remove(c);
            await db.SaveChangesAsync(ct);
            await auditoria.RegistrarAsync(http, "cotizacion_eliminada", c.Numero);
            return Results.NoContent();
        });

        g.MapGet("/{id:guid}/pdf", async (Guid id, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var uid = user.UsuarioId();
            var c = await Buscar(db, id, uid, ct, sinSeguimiento: true);
            if (c is null) return Results.NotFound();
            var empresa = await db.Empresas.AsNoTracking().SingleAsync(e => e.UsuarioId == uid, ct);
            var bytes = CotizacionPdf.Generar(c, empresa);
            return Results.File(bytes, "application/pdf", $"{c.Numero}.pdf");
        });
    }

    internal static DateOnly HoyLima() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));

    static Task<Cotizacion?> Buscar(AppDb db, Guid id, Guid uid, CancellationToken ct, bool sinSeguimiento = false)
    {
        IQueryable<Cotizacion> q = db.Cotizaciones.Include(c => c.Cliente).Include(c => c.Items.OrderBy(i => i.Orden));
        if (sinSeguimiento) q = q.AsNoTracking();
        return q.SingleOrDefaultAsync(c => c.Id == id && c.UsuarioId == uid, ct);
    }

    static async Task<IResult?> Aplicar(CotizacionDto dto, Cotizacion c, Guid uid, AppDb db, CancellationToken ct)
    {
        var errores = new Dictionary<string, string[]>();
        if (dto.Items is null || dto.Items.Count == 0) errores["items"] = ["Agrega al menos un ítem."];
        else if (dto.Items.Count > MaxItems) errores["items"] = [$"Máximo {MaxItems} ítems por cotización."];
        if (dto.ValidezDias is < 1 or > 365) errores["validezDias"] = ["La validez debe estar entre 1 y 365 días."];
        if (dto.DescuentoPorcentaje is < 0 or > 100) errores["descuentoPorcentaje"] = ["El descuento debe estar entre 0 y 100."];
        if ((dto.Condiciones ?? "").Length > 1000) errores["condiciones"] = ["Máximo 1000 caracteres."];
        if ((dto.Notas ?? "").Length > 1000) errores["notas"] = ["Máximo 1000 caracteres."];
        if (errores.Count > 0) return Results.ValidationProblem(errores);

        if (!await db.Clientes.AnyAsync(x => x.Id == dto.ClienteId && x.UsuarioId == uid, ct))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["clienteId"] = ["Elige un cliente válido."] });

        var idsProducto = dto.Items!.Where(i => i.ProductoId is not null).Select(i => i.ProductoId!.Value).Distinct().ToList();
        var productos = await db.Productos.AsNoTracking()
            .Where(p => p.UsuarioId == uid && p.Activo && idsProducto.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var items = new List<ItemCotizacion>();
        for (var n = 0; n < dto.Items!.Count; n++)
        {
            var i = dto.Items[n];
            if (i.Cantidad is <= 0 or > 9_999_999m)
                return Error($"items[{n}].cantidad", "La cantidad debe ser mayor que cero.");

            if (i.ProductoId is { } pid)
            {
                if (!productos.TryGetValue(pid, out var p))
                    return Error($"items[{n}].productoId", "El producto no existe en tu catálogo.");
                items.Add(new ItemCotizacion { ProductoId = p.Id, Codigo = p.Codigo, Descripcion = p.Descripcion,
                    Unidad = p.Unidad, Cantidad = i.Cantidad, PrecioUnitario = p.PrecioUnitario });
            }
            else
            {
                // Línea libre: el precio lo define el dueño de la cotización.
                var descripcion = (i.Descripcion ?? "").Trim();
                if (descripcion.Length is < 2 or > 250) return Error($"items[{n}].descripcion", "Describe el ítem (2 a 250 caracteres).");
                if (i.PrecioUnitario is null or < 0 or > 99_999_999m) return Error($"items[{n}].precioUnitario", "Escribe un precio válido.");
                var unidad = string.IsNullOrWhiteSpace(i.Unidad) ? "UND" : i.Unidad.Trim().ToUpperInvariant();
                if (unidad.Length > 10) return Error($"items[{n}].unidad", "Máximo 10 caracteres.");
                items.Add(new ItemCotizacion { Descripcion = descripcion, Unidad = unidad, Cantidad = i.Cantidad,
                    PrecioUnitario = CalculoCotizacion.Redondear(i.PrecioUnitario.Value) });
            }
        }

        var r = CalculoCotizacion.Calcular(items.Select(x => new CalculoCotizacion.Linea(x.Cantidad, x.PrecioUnitario)),
            dto.DescuentoPorcentaje, dto.AfectoIgv);
        if (r.Total > MaxMonto || r.Importes.Any(i => i > MaxMonto))
            return Error("items", "El monto de la cotización es demasiado grande.");
        for (var n = 0; n < items.Count; n++) { items[n].Orden = n + 1; items[n].Importe = r.Importes[n]; }

        c.ClienteId = dto.ClienteId;
        c.Fecha = dto.Fecha ?? HoyLima();
        c.ValidezDias = dto.ValidezDias;
        c.AfectoIgv = dto.AfectoIgv;
        c.DescuentoPorcentaje = dto.DescuentoPorcentaje;
        c.Condiciones = (dto.Condiciones ?? "").Trim();
        c.Notas = (dto.Notas ?? "").Trim();
        c.Items = items;
        c.Subtotal = r.Subtotal;
        c.Descuento = r.Descuento;
        c.BaseImponible = r.BaseImponible;
        c.Igv = r.Igv;
        c.Total = r.Total;
        return null;

        static IResult Error(string campo, string mensaje) =>
            Results.ValidationProblem(new Dictionary<string, string[]> { [campo] = [mensaje] });
    }

    static object Detalle(Cotizacion c) => new
    {
        c.Id, c.Numero, c.Fecha, c.ValidezDias, c.Estado, c.AfectoIgv, c.DescuentoPorcentaje,
        c.Subtotal, c.Descuento, c.BaseImponible, c.Igv, c.Total, c.Condiciones, c.Notas,
        cliente = new { c.Cliente!.Id, c.Cliente.Nombre, c.Cliente.Documento, c.Cliente.Contacto, c.Cliente.Correo, c.Cliente.Telefono },
        items = c.Items.OrderBy(i => i.Orden).Select(i => new
        {
            i.Orden, i.ProductoId, i.Codigo, i.Descripcion, i.Unidad, i.Cantidad, i.PrecioUnitario, i.Importe
        })
    };
}
