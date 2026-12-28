using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Estacionamento.Api.Application.Services;
using Estacionamento.Api.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Estacionamento.Api.Application.WhatsApp;

/// <summary>
/// Envia a confirmação pelo WhatsApp via Twilio, usando um Content Template aprovado.
///
/// Template esperado (categoria Utility, idioma pt_BR), corpo com 6 variáveis:
///   {{1}} nome do cliente | {{2}} estacionamento | {{3}} data de entrada | {{4}} placa | {{5}} vaga | {{6}} dias
/// e um botão de URL dinâmica: https://SEU-FRONT/confirmar?token={{7}}
/// (no Twilio a numeração das variáveis é única para corpo e botão; a 7 é só o token da reserva).
/// </summary>
public partial class TwilioConfirmacaoSender : IConfirmacaoSender
{
    public const string NomeHttpClient = "TwilioApi";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TwilioOptions _options;
    private readonly ILogger<TwilioConfirmacaoSender> _logger;

    public TwilioConfirmacaoSender(
        IHttpClientFactory httpClientFactory,
        IOptions<TwilioOptions> options,
        ILogger<TwilioConfirmacaoSender> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<bool> EnviarAsync(Reserva reserva, ConfiguracaoEstacionamento config)
    {
        if (!_options.EnvioConfigurado)
        {
            _logger.LogWarning("Twilio não configurado (AccountSid, AuthToken, ContentSidConfirmacao e From ou MessagingServiceSid).");
            return false;
        }

        var telefone = WhatsAppService.FormatarTelefoneInternacional(reserva.TelefoneCliente);
        if (string.IsNullOrEmpty(telefone))
        {
            _logger.LogWarning("Reserva {Id}: telefone inválido, confirmação não enviada.", reserva.Id);
            return false;
        }

        var campos = MontarCampos(reserva, config, telefone, _options);

        using var request = new HttpRequestMessage(HttpMethod.Post, $"2010-04-01/Accounts/{_options.AccountSid}/Messages.json")
        {
            Content = new FormUrlEncodedContent(campos)
        };
        var credenciais = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.AccountSid}:{_options.AuthToken}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credenciais);

        var client = _httpClientFactory.CreateClient(NomeHttpClient);
        using var response = await client.SendAsync(request);

        if (response.IsSuccessStatusCode)
            return true;

        // O corpo de erro do Twilio traz code/message (ex.: template não aprovado, número fora do sandbox, credencial inválida).
        var corpo = await response.Content.ReadAsStringAsync();
        _logger.LogError("Twilio recusou o envio da reserva {Id}: {Status} {Corpo}",
            reserva.Id, (int)response.StatusCode, corpo);
        return false;
    }

    internal static List<KeyValuePair<string, string>> MontarCampos(
        Reserva reserva, ConfiguracaoEstacionamento config, string telefone, TwilioOptions opcoes)
    {
        var nomeEstacionamento = string.IsNullOrWhiteSpace(config.NomeEstacionamento)
            ? "Estacionamento"
            : config.NomeEstacionamento;

        var vaga = reserva.TipoVaga == TipoVaga.Coberta
            ? "Coberta (sujeita à disponibilidade no momento da chegada)"
            : "Descoberta";

        var variaveis = new Dictionary<string, string>
        {
            ["1"] = LimparParametro(reserva.NomeCliente),
            ["2"] = LimparParametro(nomeEstacionamento),
            ["3"] = LimparParametro(reserva.DataEntrada.ToString("dd/MM/yyyy")),
            ["4"] = LimparParametro(reserva.PlacaVeiculo),
            ["5"] = LimparParametro(vaga),
            ["6"] = LimparParametro(reserva.QtdDias.ToString()),
            ["7"] = reserva.ConfirmacaoToken.ToString()
        };

        var campos = new List<KeyValuePair<string, string>>
        {
            new("To", $"whatsapp:+{telefone}"),
            new("ContentSid", opcoes.ContentSidConfirmacao!),
            new("ContentVariables", JsonSerializer.Serialize(variaveis))
        };

        if (!string.IsNullOrWhiteSpace(opcoes.MessagingServiceSid))
            campos.Add(new("MessagingServiceSid", opcoes.MessagingServiceSid));
        else
            campos.Add(new("From", $"whatsapp:{NormalizarRemetente(opcoes.From!)}"));

        if (!string.IsNullOrWhiteSpace(opcoes.WebhookUrl))
            campos.Add(new("StatusCallback", opcoes.WebhookUrl));

        return campos;
    }

    /// <summary>Aceita "+55 61 99999-9999", "whatsapp:+5561999999999" etc. e devolve "+5561999999999".</summary>
    internal static string NormalizarRemetente(string from)
    {
        var digitos = new string(from.Where(char.IsDigit).ToArray());
        return "+" + digitos;
    }

    /// <summary>Variáveis de template não podem ser vazias nem ter quebra de linha/tab ou 4+ espaços seguidos.</summary>
    internal static string LimparParametro(string? valor)
    {
        var limpo = EspacosRegex().Replace(valor ?? string.Empty, " ").Trim();
        return limpo.Length == 0 ? "-" : limpo;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex EspacosRegex();
}
