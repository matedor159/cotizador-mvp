using System.Security.Claims;

namespace Cotizador.Api.Seguridad;

public static class Sesion
{
    public static Guid UsuarioId(this ClaimsPrincipal usuario)
    {
        var valor = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(valor, out var id)
            ? id
            : throw new UnauthorizedAccessException("Sesión inválida.");
    }

    public static string Ip(this HttpContext http) =>
        http.Connection.RemoteIpAddress?.ToString() ?? "";
}
