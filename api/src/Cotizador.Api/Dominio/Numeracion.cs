using Cotizador.Api.Datos;
using Microsoft.EntityFrameworkCore;

namespace Cotizador.Api.Dominio;

public static class Numeracion
{
    // UPDATE ... RETURNING bloquea la fila: dos requests simultáneos nunca reciben el mismo número.
    public static async Task<string> ReservarAsync(AppDb db, Guid usuarioId, CancellationToken ct)
    {
        var filas = await db.Database
            .SqlQuery<ReservaNumero>($"""
                UPDATE empresas
                SET "SiguienteNumero" = "SiguienteNumero" + 1
                WHERE "UsuarioId" = {usuarioId}
                RETURNING "Serie", "SiguienteNumero" - 1 AS "Numero"
                """)
            .ToListAsync(ct);

        var reserva = filas.SingleOrDefault()
            ?? throw new InvalidOperationException("El usuario no tiene empresa configurada.");
        return Formatear(reserva.Serie, reserva.Numero);
    }

    public static string Formatear(string serie, int numero) => $"{serie}-{numero:D6}";

    public sealed class ReservaNumero
    {
        public string Serie { get; set; } = "";
        public int Numero { get; set; }
    }
}
