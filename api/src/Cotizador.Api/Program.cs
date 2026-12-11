using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Cotizador.Api.Datos;
using Cotizador.Api.Endpoints;
using Cotizador.Api.Seguridad;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

var conexion = config.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Falta ConnectionStrings__Postgres. Revisa tu archivo .env.");
builder.Services.AddDbContext<AppDb>(o => o.UseNpgsql(conexion));

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddHttpClient("turnstile", c => c.Timeout = TimeSpan.FromSeconds(8));
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<Auditoria>();
builder.Services.AddScoped<Captcha>();

var rutaLlaves = config["DataProtection:Ruta"];
var proteccion = builder.Services.AddDataProtection().SetApplicationName("CotizadorMVP");
if (!string.IsNullOrWhiteSpace(rutaLlaves)) proteccion.PersistKeysToFileSystem(new DirectoryInfo(rutaLlaves));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "cotizador.sesion";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = config.GetValue("Cookie:Segura", true)
            ? CookieSecurePolicy.Always
            : CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
    });

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>()
            .LogWarning("Límite de solicitudes alcanzado ip={Ip} ruta={Ruta}",
                ctx.HttpContext.Ip(), ctx.HttpContext.Request.Path);
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            new { title = "Demasiados intentos. Espera un momento y vuelve a intentarlo." }, ct);
    };
    o.AddPolicy("acceso", http => RateLimitPartition.GetFixedWindowLimiter(http.Ip(),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
        RateLimitPartition.GetFixedWindowLimiter(http.Ip(),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 240, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// Solo activar cuando la API queda detrás del contenedor web (red interna).
if (config.GetValue("Proxy:ConfiarEncabezados", false))
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.ForwardLimit = 1;
        o.KnownNetworks.Clear();
        o.KnownProxies.Clear();
    });
}

var app = builder.Build();

if (config.GetValue("Proxy:ConfiarEncabezados", false)) app.UseForwardedHeaders();

app.UseExceptionHandler(e => e.Run(async http =>
{
    var error = http.Features.Get<IExceptionHandlerFeature>()?.Error;
    var log = http.RequestServices.GetRequiredService<ILogger<Program>>();
    if (error is UnauthorizedAccessException)
    {
        http.Response.StatusCode = 401;
        return;
    }
    if (error is BadHttpRequestException)
    {
        http.Response.StatusCode = 400;
        await http.Response.WriteAsJsonAsync(new { title = "La solicitud no tiene un formato válido." });
        return;
    }
    log.LogError(error, "Error no controlado en {Ruta}", http.Request.Path);
    http.Response.StatusCode = 500;
    await http.Response.WriteAsJsonAsync(new { title = "Ocurrió un error inesperado. Intenta nuevamente." });
}));

app.Use(async (http, next) =>
{
    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    http.Response.Headers["Cache-Control"] = "no-store";
    await next();
});

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok" })).AllowAnonymous().DisableRateLimiting();
AuthEndpoints.Map(app);
CatalogoEndpoints.Map(app);
CotizacionEndpoints.Map(app);
ResumenEndpoints.Map(app);

await Inicio.PrepararBaseDeDatosAsync(app);
app.Run();

public partial class Program;
