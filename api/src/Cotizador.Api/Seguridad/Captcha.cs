namespace Cotizador.Api.Seguridad;

public sealed class Captcha(IHttpClientFactory http, IConfiguration config, ILogger<Captcha> log)
{
    public bool Activo => !string.IsNullOrWhiteSpace(config["Turnstile:ClaveSecreta"]);

    public async Task<bool> ValidarAsync(string? token, string ip, CancellationToken ct)
    {
        if (!Activo) return true;
        if (string.IsNullOrWhiteSpace(token)) return false;
        try
        {
            var cliente = http.CreateClient("turnstile");
            var respuesta = await cliente.PostAsync("https://challenges.cloudflare.com/turnstile/v0/siteverify",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["secret"] = config["Turnstile:ClaveSecreta"]!,
                    ["response"] = token,
                    ["remoteip"] = ip
                }), ct);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<RespuestaTurnstile>(cancellationToken: ct);
            return cuerpo?.success == true;
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "No se pudo verificar el CAPTCHA");
            return false;
        }
    }

    private sealed record RespuestaTurnstile(bool success);
}
