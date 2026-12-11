using System.Security.Claims;
using Cotizador.Api.Datos;
using Cotizador.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Cotizador.Api.Endpoints;

public static class ResumenEndpoints
{
    static readonly int[] Periodos = [7, 15, 30, 90, 180, 365];

    public static void Map(WebApplication app)
    {
        app.MapGet("/api/resumen", async (int? dias, ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var uid = user.UsuarioId();
            var d = Periodos.Contains(dias ?? 30) ? dias ?? 30 : 30;
            var hasta = CotizacionEndpoints.HoyLima();
            var desde = hasta.AddDays(-(d - 1));

            var periodo = await db.Cotizaciones.AsNoTracking()
                .Where(c => c.UsuarioId == uid && c.Fecha >= desde && c.Fecha <= hasta)
                .Select(c => new { c.Fecha, c.Estado, c.Total })
                .ToListAsync(ct);

            var aceptadas = periodo.Where(c => c.Estado == EstadoCotizacion.Aceptada).ToList();
            var decididas = periodo.Count(c => c.Estado is EstadoCotizacion.Aceptada or EstadoCotizacion.Rechazada);

            var porDia = d <= 30;
            var claves = porDia
                ? Enumerable.Range(0, d).Select(i => desde.AddDays(i)).Select(f => (f, f.ToString("dd/MM"))).ToList()
                : Enumerable.Range(0, 13).Select(i => new DateOnly(hasta.Year, hasta.Month, 1).AddMonths(-i))
                    .Where(f => f.AddMonths(1) > desde).OrderBy(f => f)
                    .Select(f => (f, f.ToString("MM/yy"))).ToList();
            DateOnly Grupo(DateOnly f) => porDia ? f : new DateOnly(f.Year, f.Month, 1);

            var serie = claves.Select(k => new
            {
                etiqueta = k.Item2,
                cotizado = periodo.Where(c => Grupo(c.Fecha) == k.f).Sum(c => c.Total),
                aceptado = aceptadas.Where(c => Grupo(c.Fecha) == k.f).Sum(c => c.Total)
            });

            var ultimas = await db.Cotizaciones.AsNoTracking().Where(c => c.UsuarioId == uid)
                .OrderByDescending(c => c.CreadoEn).Take(6)
                .Select(c => new { c.Id, c.Numero, c.Fecha, cliente = c.Cliente!.Nombre, c.Estado, c.Total })
                .ToListAsync(ct);

            return Results.Ok(new
            {
                dias = d,
                desde,
                hasta,
                montoCotizado = periodo.Sum(c => c.Total),
                montoAceptado = aceptadas.Sum(c => c.Total),
                cotizaciones = periodo.Count,
                tasaAceptacion = decididas == 0 ? 0m : Math.Round(100m * aceptadas.Count / decididas, 1),
                clientes = await db.Clientes.CountAsync(c => c.UsuarioId == uid, ct),
                productos = await db.Productos.CountAsync(p => p.UsuarioId == uid && p.Activo, ct),
                porEstado = Enum.GetValues<EstadoCotizacion>().ToDictionary(e => e.ToString(), e => periodo.Count(c => c.Estado == e)),
                serie,
                ultimas
            });
        });
    }
}
