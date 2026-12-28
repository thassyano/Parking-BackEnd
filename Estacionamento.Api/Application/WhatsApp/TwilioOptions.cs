namespace Estacionamento.Api.Application.WhatsApp;

/// <summary>
/// Configuração do envio ativo de confirmações pelo Twilio (WhatsApp). Vem de variáveis de ambiente (Railway),
/// p.ex. <c>Twilio__AccountSid=AC...</c> e <c>Twilio__AuthToken=...</c>. Segredos não ficam no banco.
/// </summary>
public class TwilioOptions
{
    public const string Secao = "Twilio";

    public string? AccountSid { get; set; }

    public string? AuthToken { get; set; }

    /// <summary>Número remetente do WhatsApp em formato E.164 (ex.: +5561999999999). Ignorado se houver MessagingServiceSid.</summary>
    public string? From { get; set; }

    /// <summary>Opcional: Messaging Service (MG...) em vez de um número fixo.</summary>
    public string? MessagingServiceSid { get; set; }

    /// <summary>SID (HX...) do Content Template de confirmação, aprovado pela Meta via Twilio.</summary>
    public string? ContentSidConfirmacao { get; set; }

    /// <summary>
    /// URL pública completa do webhook de status, exatamente como cadastrada no Twilio
    /// (ex.: https://api.seudominio.com/api/whatsapp/webhook). Usada como StatusCallback e para validar a assinatura.
    /// </summary>
    public string? WebhookUrl { get; set; }

    public bool EnvioConfigurado =>
        !string.IsNullOrWhiteSpace(AccountSid)
        && !string.IsNullOrWhiteSpace(AuthToken)
        && !string.IsNullOrWhiteSpace(ContentSidConfirmacao)
        && (!string.IsNullOrWhiteSpace(From) || !string.IsNullOrWhiteSpace(MessagingServiceSid));
}
