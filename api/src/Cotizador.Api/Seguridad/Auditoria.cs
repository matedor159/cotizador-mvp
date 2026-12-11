using System.Security.Claims;
using Cotizador.Api.Datos;

namespace Cotizador.Api.Seguridad;

public sealed class Auditoria(AppDb db, ILogger<Auditoria> log)
{
    public async Task RegistrarAsync(HttpContext http, string evento, string detalle = "", Guid? usuarioId = null)
    {
        usuarioId ??= Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        var ip = http.Ip();
        log.LogInformation("AUDITORIA {Evento} usuario={UsuarioId} ip={Ip} {Detalle}", evento, usuarioId, ip, detalle);
        db.Auditoria.Add(new RegistroAuditoria
        {
            UsuarioId = usuarioId,
            Evento = evento,
            Detalle = detalle.Length > 500 ? detalle[..500] : detalle,
            Ip = ip
        });
        await db.SaveChangesAsync();
    }
}
