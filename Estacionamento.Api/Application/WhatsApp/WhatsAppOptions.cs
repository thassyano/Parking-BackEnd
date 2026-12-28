namespace Estacionamento.Api.Application.WhatsApp;

/// <summary>
/// Configuração do envio ativo de confirmações pela WhatsApp Cloud API (Meta). Vem de variáveis de ambiente
/// (Railway), p.ex. <c>WhatsApp__Meta__AccessToken=...</c>. Segredos não ficam no banco.
/// </summary>
public class WhatsAppOptions
{
    public const string Secao = "WhatsApp";

    public MetaCloudOptions Meta { get; set; } = new();
}

public class MetaCloudOptions
{
    public string ApiVersion { get; set; } = "v21.0";

    /// <summary>ID do número no WhatsApp Manager (não é o telefone).</summary>
    public string? PhoneNumberId { get; set; }

    /// <summary>Token permanente de usuário do sistema (whatsapp_business_messaging).</summary>
    public string? AccessToken { get; set; }

    /// <summary>Nome do template de confirmação aprovado (categoria Utility).</summary>
    public string TemplateConfirmacao { get; set; } = "confirmacao_reserva";

    public string IdiomaTemplate { get; set; } = "pt_BR";

    /// <summary>Texto que a Meta devolve no handshake do webhook (GET). Você escolhe o valor.</summary>
    public string? WebhookVerifyToken { get; set; }

    /// <summary>App Secret do app Meta, usado para validar a assinatura X-Hub-Signature-256.</summary>
    public string? AppSecret { get; set; }

    public bool EnvioConfigurado =>
        !string.IsNullOrWhiteSpace(PhoneNumberId) && !string.IsNullOrWhiteSpace(AccessToken);
}
