using System.Security.Cryptography;
using System.Text;
using Estacionamento.Api.Application.WhatsApp;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Estacionamento.Api.Controllers;

/// <summary>
/// Webhook de status do Twilio (sent/delivered/read/failed/undelivered). Rota pública (o Twilio chama sem JWT),
/// por isso o POST exige assinatura válida no cabeçalho X-Twilio-Signature (HMAC-SHA1 com o Auth Token).
/// </summary>
[ApiController]
[Route("api/whatsapp/webhook")]
public class WhatsAppWebhookController : ControllerBase
{
    private readonly TwilioOptions _twilio;
    private readonly ILogger<WhatsAppWebhookController> _logger;

    public WhatsAppWebhookController(IOptions<TwilioOptions> options, ILogger<WhatsAppWebhookController> logger)
    {
        _twilio = options.Value;
        _logger = logger;
    }

    [HttpPost]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> Receber()
    {
        var form = await Request.ReadFormAsync();
        var parametros = form.ToDictionary(p => p.Key, p => p.Value.ToString());

        if (!AssinaturaValida(_twilio.WebhookUrl, parametros, Request.Headers["X-Twilio-Signature"].ToString(), _twilio.AuthToken))
        {
            _logger.LogWarning("Webhook Twilio com assinatura inválida, ou WebhookUrl/AuthToken não configurados.");
            return Unauthorized();
        }

        parametros.TryGetValue("MessageSid", out var sid);
        parametros.TryGetValue("MessageStatus", out var status);
        parametros.TryGetValue("To", out var destino);

        if (status is "failed" or "undelivered")
        {
            parametros.TryGetValue("ErrorCode", out var codigo);
            _logger.LogWarning("WhatsApp: entrega FALHOU (msg {Id}, dest. {Destino}): {Status} erro {Erro}",
                sid, destino, status, codigo);
        }
        else
        {
            _logger.LogInformation("WhatsApp: mensagem {Id} -> {Status}", sid, status);
        }

        // Sempre 200 para payload autenticado: o Twilio reenvia em caso de erro e isso só duplica eventos.
        return Ok();
    }

    /// <summary>
    /// Assinatura do Twilio: Base64(HMAC-SHA1(authToken, url + para cada parâmetro em ordem alfabética: nome + valor)).
    /// A URL precisa ser exatamente a cadastrada no Twilio (por isso vem da configuração, não do request, que atrás do proxy do Railway chega como http).
    /// </summary>
    internal static bool AssinaturaValida(
        string? url, IDictionary<string, string> parametros, string? assinatura, string? authToken)
    {
        if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(authToken) || string.IsNullOrEmpty(assinatura))
            return false;

        var texto = new StringBuilder(url);
        foreach (var par in parametros.OrderBy(p => p.Key, StringComparer.Ordinal))
            texto.Append(par.Key).Append(par.Value);

        var esperado = Convert.ToBase64String(
            HMACSHA1.HashData(Encoding.UTF8.GetBytes(authToken), Encoding.UTF8.GetBytes(texto.ToString())));

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(assinatura), Encoding.UTF8.GetBytes(esperado));
    }
}
