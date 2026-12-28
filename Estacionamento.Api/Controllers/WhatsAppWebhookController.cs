using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Estacionamento.Api.Application.WhatsApp;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Estacionamento.Api.Controllers;

/// <summary>
/// Webhook da WhatsApp Cloud API. Rota pública (a Meta chama sem JWT), por isso:
/// o GET exige o verify token e o POST exige assinatura HMAC-SHA256 válida (X-Hub-Signature-256).
/// </summary>
[ApiController]
[Route("api/whatsapp/webhook")]
public class WhatsAppWebhookController : ControllerBase
{
    private readonly MetaCloudOptions _meta;
    private readonly ILogger<WhatsAppWebhookController> _logger;

    public WhatsAppWebhookController(IOptions<WhatsAppOptions> options, ILogger<WhatsAppWebhookController> logger)
    {
        _meta = options.Value.Meta;
        _logger = logger;
    }

    /// <summary>Handshake de verificação ao cadastrar a URL no painel da Meta.</summary>
    [HttpGet]
    public IActionResult Verificar(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? token,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        if (mode == "subscribe"
            && !string.IsNullOrEmpty(_meta.WebhookVerifyToken)
            && IgualTempoConstante(token, _meta.WebhookVerifyToken))
            return Content(challenge ?? string.Empty, "text/plain");

        return Forbid();
    }

    /// <summary>Recebe status de entrega (sent/delivered/read/failed) e mensagens do cliente.</summary>
    [HttpPost]
    public async Task<IActionResult> Receber()
    {
        using var ms = new MemoryStream();
        await Request.Body.CopyToAsync(ms);
        var corpo = ms.ToArray();

        if (!AssinaturaValida(corpo, Request.Headers["X-Hub-Signature-256"].ToString(), _meta.AppSecret))
        {
            _logger.LogWarning("Webhook WhatsApp com assinatura inválida ou AppSecret não configurado.");
            return Unauthorized();
        }

        try
        {
            using var doc = JsonDocument.Parse(corpo);
            foreach (var status in ExtrairStatus(doc.RootElement))
            {
                if (status.Status == "failed")
                    _logger.LogWarning("WhatsApp: entrega FALHOU (msg {Id}, dest. {Destino}): {Erro}",
                        status.Id, status.Destino, status.Erro);
                else
                    _logger.LogInformation("WhatsApp: mensagem {Id} -> {Status}", status.Id, status.Status);
            }
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Webhook WhatsApp com JSON inválido.");
        }

        // Sempre 200 para payload autenticado: a Meta reenvia em caso de erro e isso só duplica eventos.
        return Ok();
    }

    internal static bool AssinaturaValida(byte[] corpo, string cabecalho, string? appSecret)
    {
        if (string.IsNullOrEmpty(appSecret) || !cabecalho.StartsWith("sha256=", StringComparison.Ordinal))
            return false;

        var esperado = "sha256=" + Convert.ToHexString(
            HMACSHA256.HashData(Encoding.UTF8.GetBytes(appSecret), corpo)).ToLowerInvariant();

        return IgualTempoConstante(cabecalho, esperado);
    }

    internal static IEnumerable<(string Id, string Status, string Destino, string? Erro)> ExtrairStatus(JsonElement raiz)
    {
        if (!raiz.TryGetProperty("entry", out var entries) || entries.ValueKind != JsonValueKind.Array)
            yield break;

        foreach (var entry in entries.EnumerateArray())
        {
            if (!entry.TryGetProperty("changes", out var changes) || changes.ValueKind != JsonValueKind.Array) continue;

            foreach (var change in changes.EnumerateArray())
            {
                if (!change.TryGetProperty("value", out var value)
                    || !value.TryGetProperty("statuses", out var statuses)
                    || statuses.ValueKind != JsonValueKind.Array) continue;

                foreach (var s in statuses.EnumerateArray())
                {
                    string? erro = null;
                    if (s.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Array && errs.GetArrayLength() > 0)
                    {
                        var e = errs[0];
                        var code = e.TryGetProperty("code", out var c) ? c.ToString() : "?";
                        var title = e.TryGetProperty("title", out var t) ? t.GetString() : null;
                        erro = $"{code} {title}".Trim();
                    }

                    yield return (
                        s.TryGetProperty("id", out var id) ? id.GetString() ?? "" : "",
                        s.TryGetProperty("status", out var st) ? st.GetString() ?? "" : "",
                        s.TryGetProperty("recipient_id", out var r) ? r.GetString() ?? "" : "",
                        erro);
                }
            }
        }
    }

    private static bool IgualTempoConstante(string? a, string b) =>
        a is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
