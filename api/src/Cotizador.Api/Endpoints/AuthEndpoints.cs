using System.Net.Mail;
using System.Security.Claims;
using Cotizador.Api.Datos;
using Cotizador.Api.Seguridad;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cotizador.Api.Endpoints;

public static class AuthEndpoints
{
    const int MaxIntentos = 5;
    static readonly TimeSpan Bloqueo = TimeSpan.FromMinutes(15);

    public record RegistroDto(string Nombre, string Correo, string Clave, string? TokenCaptcha);
    public record LoginDto(string Correo, string Clave, string? TokenCaptcha);

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/auth");

        app.MapGet("/api/config/publica", (IConfiguration config) => Results.Ok(new
        {
            registroHabilitado = RegistroHabilitado(config),
            turnstileSiteKey = config["Turnstile:ClaveSitio"] ?? ""
        })).AllowAnonymous();

        g.MapPost("/registro", async (RegistroDto dto, HttpContext http, AppDb db, IPasswordHasher<Usuario> hasher,
            Captcha captcha, Auditoria auditoria, IConfiguration config, CancellationToken ct) =>
        {
            if (!RegistroHabilitado(config))
                return Results.Problem("El registro está desactivado en esta instalación.", statusCode: 403);
            if (!await captcha.ValidarAsync(dto.TokenCaptcha, http.Ip(), ct))
                return Results.Problem("Completa la verificación de seguridad.", statusCode: 400);

            var nombre = (dto.Nombre ?? "").Trim();
            var correo = NormalizarCorreo(dto.Correo);
            var errores = new Dictionary<string, string[]>();
            if (nombre.Length is < 2 or > 80) errores["nombre"] = ["Escribe un nombre de 2 a 80 caracteres."];
            if (correo is null) errores["correo"] = ["Escribe un correo válido."];
            if ((dto.Clave ?? "").Length is < 8 or > 128) errores["clave"] = ["La contraseña debe tener entre 8 y 128 caracteres."];
            if (errores.Count > 0) return Results.ValidationProblem(errores);

            if (await db.Usuarios.AnyAsync(u => u.Correo == correo, ct))
                return Results.Problem("No se pudo crear la cuenta con ese correo.", statusCode: 409);

            var usuario = new Usuario { Nombre = nombre, Correo = correo! };
            usuario.HashClave = hasher.HashPassword(usuario, dto.Clave!);
            usuario.Empresa = new Empresa { UsuarioId = usuario.Id, RazonSocial = nombre, Correo = correo! };
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync(ct);

            await IniciarSesionAsync(http, usuario);
            await auditoria.RegistrarAsync(http, "registro", correo!, usuario.Id);
            return Results.Ok(Perfil(usuario));
        }).AllowAnonymous().RequireRateLimiting("acceso");

        g.MapPost("/login", async (LoginDto dto, HttpContext http, AppDb db, IPasswordHasher<Usuario> hasher,
            Captcha captcha, Auditoria auditoria, CancellationToken ct) =>
        {
            if (!await captcha.ValidarAsync(dto.TokenCaptcha, http.Ip(), ct))
                return Results.Problem("Completa la verificación de seguridad.", statusCode: 400);

            var correo = NormalizarCorreo(dto.Correo);
            var usuario = correo is null ? null
                : await db.Usuarios.Include(u => u.Empresa).SingleOrDefaultAsync(u => u.Correo == correo, ct);
            var ahora = DateTimeOffset.UtcNow;

            if (usuario?.BloqueadoHasta is { } hasta && hasta > ahora)
            {
                await auditoria.RegistrarAsync(http, "login_bloqueado", correo!, usuario.Id);
                var minutos = Math.Max(1, (int)Math.Ceiling((hasta - ahora).TotalMinutes));
                return Results.Problem($"Cuenta bloqueada temporalmente. Intenta en {minutos} min.", statusCode: 429);
            }

            // Se verifica un hash aunque el correo no exista, para no revelar cuáles están registrados.
            var objetivo = usuario ?? new Usuario { HashClave = HashFicticio(hasher) };
            var resultado = hasher.VerifyHashedPassword(objetivo, objetivo.HashClave, dto.Clave ?? "");

            if (usuario is null || resultado == PasswordVerificationResult.Failed)
            {
                if (usuario is not null)
                {
                    usuario.IntentosFallidos++;
                    if (usuario.IntentosFallidos >= MaxIntentos)
                    {
                        usuario.BloqueadoHasta = ahora.Add(Bloqueo);
                        usuario.IntentosFallidos = 0;
                        await auditoria.RegistrarAsync(http, "cuenta_bloqueada", correo!, usuario.Id);
                    }
                    await db.SaveChangesAsync(ct);
                }
                await auditoria.RegistrarAsync(http, "login_fallido", correo ?? "(correo inválido)", usuario?.Id);
                return Results.Problem("Correo o contraseña incorrectos.", statusCode: 401);
            }

            if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
                usuario.HashClave = hasher.HashPassword(usuario, dto.Clave!);
            usuario.IntentosFallidos = 0;
            usuario.BloqueadoHasta = null;
            await db.SaveChangesAsync(ct);

            await IniciarSesionAsync(http, usuario);
            await auditoria.RegistrarAsync(http, "login_ok", "", usuario.Id);
            return Results.Ok(Perfil(usuario));
        }).AllowAnonymous().RequireRateLimiting("acceso");

        g.MapPost("/salir", async (HttpContext http, Auditoria auditoria) =>
        {
            await auditoria.RegistrarAsync(http, "logout");
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        });

        g.MapGet("/yo", async (ClaimsPrincipal user, AppDb db, CancellationToken ct) =>
        {
            var id = user.UsuarioId();
            var usuario = await db.Usuarios.Include(u => u.Empresa).SingleOrDefaultAsync(u => u.Id == id, ct);
            return usuario is null ? Results.Unauthorized() : Results.Ok(Perfil(usuario));
        });
    }

    static bool RegistroHabilitado(IConfiguration config) => config.GetValue("Registro:Habilitado", true);

    static object Perfil(Usuario u) => new { u.Nombre, u.Correo, empresa = u.Empresa?.RazonSocial ?? u.Nombre };

    static string? NormalizarCorreo(string? correo)
    {
        var c = (correo ?? "").Trim().ToLowerInvariant();
        if (c.Length is < 5 or > 160) return null;
        return MailAddress.TryCreate(c, out var m) && m.Address == c ? c : null;
    }

    static string? _hashFicticio;
    static string HashFicticio(IPasswordHasher<Usuario> hasher) =>
        _hashFicticio ??= hasher.HashPassword(new Usuario(), Guid.NewGuid().ToString());

    static async Task IniciarSesionAsync(HttpContext http, Usuario u)
    {
        var identidad = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new Claim(ClaimTypes.Name, u.Nombre)
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad),
            new AuthenticationProperties { IsPersistent = true });
    }
}
