using System.Security.Claims;
using System.Text.RegularExpressions;
using Cotizador.Api.Datos;
using Cotizador.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Cotizador.Api.Endpoints;

public static partial class CatalogoEndpoints
{
    public record EmpresaDto(string RazonSocial, string Ruc, string Direccion, string Telefono, string Correo,
        string Serie, string CondicionesPorDefecto);
    public record ClienteDto(string Nombre, string Documento, string Contacto, string Telefono, string Correo, string Direccion);
    public record ProductoDto(string Codigo, string Descripcion, string Unidad, decimal PrecioUnitario);

    [GeneratedRegex("^[0-9]{8}$|^[0-9]{11}$")] private static partial Regex DocumentoValido();
    [GeneratedRegex("^[A-Z0-9]{1,6}$")] private static partial Regex SerieValida();

    public static void Map(WebApplication app)
    {
        app.MapGet("/api/empresa", async (ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var id = user.UsuarioId();
            var e = await db.Empresas.AsNoTracking().SingleAsync(x => x.UsuarioId == id, ct);
            return Results.Ok(new EmpresaDto(e.RazonSocial, e.Ruc, e.Direccion, e.Telefono, e.Correo, e.Serie, e.CondicionesPorDefecto));
        });

        app.MapPut("/api/empresa", async (EmpresaDto dto, ClaimsPrincipal user, HttpContext http, AppDb db,
            Auditoria auditoria, CancellationToken ct) =>
        {
            var errores = new Dictionary<string, string[]>();
            var serie = (dto.Serie ?? "").Trim().ToUpperInvariant();
            Texto(errores, "razonSocial", dto.RazonSocial, 2, 160);
            if (!string.IsNullOrWhiteSpace(dto.Ruc) && !Regex.IsMatch(dto.Ruc.Trim(), "^[0-9]{11}$"))
                errores["ruc"] = ["El RUC debe tener 11 dígitos."];
            if (!SerieValida().IsMatch(serie)) errores["serie"] = ["La serie admite de 1 a 6 letras o números."];
            Texto(errores, "direccion", dto.Direccion, 0, 250);
            Texto(errores, "telefono", dto.Telefono, 0, 30);
            Texto(errores, "correo", dto.Correo, 0, 160);
            Texto(errores, "condicionesPorDefecto", dto.CondicionesPorDefecto, 0, 1000);
            if (errores.Count > 0) return Results.ValidationProblem(errores);

            var id = user.UsuarioId();
            var e = await db.Empresas.SingleAsync(x => x.UsuarioId == id, ct);
            e.RazonSocial = dto.RazonSocial.Trim();
            e.Ruc = (dto.Ruc ?? "").Trim();
            e.Direccion = (dto.Direccion ?? "").Trim();
            e.Telefono = (dto.Telefono ?? "").Trim();
            e.Correo = (dto.Correo ?? "").Trim();
            e.Serie = serie;
            e.CondicionesPorDefecto = (dto.CondicionesPorDefecto ?? "").Trim();
            await db.SaveChangesAsync(ct);
            await auditoria.RegistrarAsync(http, "empresa_actualizada", e.RazonSocial);
            return Results.NoContent();
        });

        var clientes = app.MapGroup("/api/clientes");

        clientes.MapGet("/", async (string? q, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var id = user.UsuarioId();
            var consulta = db.Clientes.AsNoTracking().Where(c => c.UsuarioId == id);
            if (!string.IsNullOrWhiteSpace(q) && q.Length <= 100)
            {
                var patron = $"%{EscaparLike(q.Trim())}%";
                consulta = consulta.Where(c => EF.Functions.ILike(c.Nombre, patron, "\\") || EF.Functions.ILike(c.Documento, patron, "\\"));
            }
            return Results.Ok(await consulta.OrderBy(c => c.Nombre).Take(500).ToListAsync(ct));
        });

        clientes.MapPost("/", async (ClienteDto dto, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            if (ValidarCliente(dto) is { } errores) return Results.ValidationProblem(errores);
            var c = new Cliente { UsuarioId = user.UsuarioId() };
            Copiar(dto, c);
            db.Clientes.Add(c);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/clientes/{c.Id}", c);
        });

        clientes.MapPut("/{id:guid}", async (Guid id, ClienteDto dto, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            if (ValidarCliente(dto) is { } errores) return Results.ValidationProblem(errores);
            var uid = user.UsuarioId();
            var c = await db.Clientes.SingleOrDefaultAsync(x => x.Id == id && x.UsuarioId == uid, ct);
            if (c is null) return Results.NotFound();
            Copiar(dto, c);
            await db.SaveChangesAsync(ct);
            return Results.Ok(c);
        });

        clientes.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var uid = user.UsuarioId();
            var c = await db.Clientes.SingleOrDefaultAsync(x => x.Id == id && x.UsuarioId == uid, ct);
            if (c is null) return Results.NotFound();
            if (await db.Cotizaciones.AnyAsync(x => x.ClienteId == id && x.UsuarioId == uid, ct))
                return Results.Problem("El cliente tiene cotizaciones registradas y no se puede eliminar.", statusCode: 409);
            db.Clientes.Remove(c);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        var productos = app.MapGroup("/api/productos");

        productos.MapGet("/", async (string? q, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var id = user.UsuarioId();
            var consulta = db.Productos.AsNoTracking().Where(p => p.UsuarioId == id && p.Activo);
            if (!string.IsNullOrWhiteSpace(q) && q.Length <= 100)
            {
                var patron = $"%{EscaparLike(q.Trim())}%";
                consulta = consulta.Where(p => EF.Functions.ILike(p.Descripcion, patron, "\\") || EF.Functions.ILike(p.Codigo, patron, "\\"));
            }
            return Results.Ok(await consulta.OrderBy(p => p.Descripcion).Take(500).ToListAsync(ct));
        });

        productos.MapPost("/", async (ProductoDto dto, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            if (ValidarProducto(dto) is { } errores) return Results.ValidationProblem(errores);
            var uid = user.UsuarioId();
            var codigo = dto.Codigo.Trim().ToUpperInvariant();
            if (await db.Productos.AnyAsync(p => p.UsuarioId == uid && p.Codigo == codigo, ct))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["codigo"] = ["Ya tienes un producto con ese código."] });
            var p = new Producto { UsuarioId = uid };
            Copiar(dto, p);
            db.Productos.Add(p);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/productos/{p.Id}", p);
        });

        productos.MapPut("/{id:guid}", async (Guid id, ProductoDto dto, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            if (ValidarProducto(dto) is { } errores) return Results.ValidationProblem(errores);
            var uid = user.UsuarioId();
            var p = await db.Productos.SingleOrDefaultAsync(x => x.Id == id && x.UsuarioId == uid && x.Activo, ct);
            if (p is null) return Results.NotFound();
            var codigo = dto.Codigo.Trim().ToUpperInvariant();
            if (await db.Productos.AnyAsync(x => x.UsuarioId == uid && x.Codigo == codigo && x.Id != id, ct))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["codigo"] = ["Ya tienes un producto con ese código."] });
            Copiar(dto, p);
            await db.SaveChangesAsync(ct);
            return Results.Ok(p);
        });

        productos.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var uid = user.UsuarioId();
            var p = await db.Productos.SingleOrDefaultAsync(x => x.Id == id && x.UsuarioId == uid, ct);
            if (p is null) return Results.NotFound();
            db.Productos.Remove(p);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }

    internal static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    static void Texto(Dictionary<string, string[]> errores, string campo, string? valor, int min, int max)
    {
        var largo = (valor ?? "").Trim().Length;
        if (largo < min || largo > max)
            errores[campo] = [min > 0 ? $"Debe tener entre {min} y {max} caracteres." : $"Máximo {max} caracteres."];
    }

    static Dictionary<string, string[]>? ValidarCliente(ClienteDto dto)
    {
        var errores = new Dictionary<string, string[]>();
        Texto(errores, "nombre", dto.Nombre, 2, 160);
        if (!string.IsNullOrWhiteSpace(dto.Documento) && !DocumentoValido().IsMatch(dto.Documento.Trim()))
            errores["documento"] = ["Usa un DNI de 8 dígitos o un RUC de 11."];
        Texto(errores, "contacto", dto.Contacto, 0, 120);
        Texto(errores, "telefono", dto.Telefono, 0, 30);
        Texto(errores, "correo", dto.Correo, 0, 160);
        Texto(errores, "direccion", dto.Direccion, 0, 250);
        return errores.Count > 0 ? errores : null;
    }

    static Dictionary<string, string[]>? ValidarProducto(ProductoDto dto)
    {
        var errores = new Dictionary<string, string[]>();
        Texto(errores, "codigo", dto.Codigo, 1, 30);
        Texto(errores, "descripcion", dto.Descripcion, 2, 250);
        Texto(errores, "unidad", dto.Unidad, 1, 10);
        if (dto.PrecioUnitario is < 0 or > 99_999_999m) errores["precioUnitario"] = ["Escribe un precio válido."];
        return errores.Count > 0 ? errores : null;
    }

    static void Copiar(ClienteDto d, Cliente c)
    {
        c.Nombre = d.Nombre.Trim();
        c.Documento = (d.Documento ?? "").Trim();
        c.Contacto = (d.Contacto ?? "").Trim();
        c.Telefono = (d.Telefono ?? "").Trim();
        c.Correo = (d.Correo ?? "").Trim();
        c.Direccion = (d.Direccion ?? "").Trim();
    }

    static void Copiar(ProductoDto d, Producto p)
    {
        p.Codigo = d.Codigo.Trim().ToUpperInvariant();
        p.Descripcion = d.Descripcion.Trim();
        p.Unidad = d.Unidad.Trim().ToUpperInvariant();
        p.PrecioUnitario = Math.Round(d.PrecioUnitario, 2, MidpointRounding.AwayFromZero);
    }
}
