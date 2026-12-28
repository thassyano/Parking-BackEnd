using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Estacionamento.Api.Application.Services;
using Estacionamento.Api.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Estacionamento.Api.Application.WhatsApp;

/// <summary>
/// Envia a confirmação pela WhatsApp Cloud API (Meta) usando um template aprovado.
///
/// Template esperado (categoria Utility, idioma pt_BR), corpo com 6 variáveis:
///   {{1}} nome do cliente | {{2}} estacionamento | {{3}} data de entrada | {{4}} placa | {{5}} vaga | {{6}} dias
/// e um botão "Visitar site" com URL dinâmica: https://SEU-FRONT/confirmar?token={{1}}
/// (o parâmetro do botão é só o token da reserva).
/// </summary>
public class MetaConfirmacaoSender : IConfirmacaoSender
{
    public const string NomeHttpClient = "MetaCloudApi";

    private static readonly Regex Espacos = new(@"\s+", RegexOptions.Compiled);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly WhatsAppOptions _options;
    private readonly ILogger<MetaConfirmacaoSender> _logger;

    public MetaConfirmacaoSender(
        IHttpClientFactory httpClientFactory,
        IOptions<WhatsAppOptions> options,
        ILogger<MetaConfirmacaoSender> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<bool> EnviarAsync(Reserva reserva, ConfiguracaoEstacionamento config)
    {
        var meta = _options.Meta;
        if (!meta.EnvioConfigurado)
        {
            _logger.LogWarning("Meta Cloud API não configurada (WhatsApp:Meta:PhoneNumberId e AccessToken).");
            return false;
        }

        var telefone = WhatsAppService.FormatarTelefoneInternacional(reserva.TelefoneCliente);
        if (string.IsNullOrEmpty(telefone))
        {
            _logger.LogWarning("Reserva {Id}: telefone inválido, confirmação não enviada.", reserva.Id);
            return false;
        }

        var payload = MontarPayload(reserva, config, telefone, meta);

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{meta.ApiVersion}/{meta.PhoneNumberId}/messages")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", meta.AccessToken);

        var client = _httpClientFactory.CreateClient(NomeHttpClient);
        using var response = await client.SendAsync(request);

        if (response.IsSuccessStatusCode)
            return true;

        // O corpo de erro da Meta traz code/message (ex.: template não aprovado, token expirado, fora da allowlist).
        var corpo = await response.Content.ReadAsStringAsync();
        _logger.LogError("Meta Cloud API recusou o envio da reserva {Id}: {Status} {Corpo}",
            reserva.Id, (int)response.StatusCode, corpo);
        return false;
    }

    internal static object MontarPayload(Reserva reserva, ConfiguracaoEstacionamento config, string telefone, MetaCloudOptions meta)
    {
        var nomeEstacionamento = string.IsNullOrWhiteSpace(config.NomeEstacionamento)
            ? "Estacionamento"
            : config.NomeEstacionamento;

        var vaga = reserva.TipoVaga == TipoVaga.Coberta
            ? "Coberta (sujeita à disponibilidade no momento da chegada)"
            : "Descoberta";

        var corpo = new[]
        {
            reserva.NomeCliente,
            nomeEstacionamento,
            reserva.DataEntrada.ToString("dd/MM/yyyy"),
            reserva.PlacaVeiculo ?? "-",
            vaga,
            reserva.QtdDias.ToString()
        }.Select(v => new { type = "text", text = LimparParametro(v) }).ToArray();

        return new
        {
            messaging_product = "whatsapp",
            recipient_type = "individual",
            to = telefone,
            type = "template",
            template = new
            {
                name = meta.TemplateConfirmacao,
                language = new { code = meta.IdiomaTemplate },
                components = new object[]
                {
                    new { type = "body", parameters = corpo },
                    new
                    {
                        type = "button",
                        sub_type = "url",
                        index = "0",
                        parameters = new[] { new { type = "text", text = reserva.ConfirmacaoToken.ToString() } }
                    }
                }
            }
        };
    }

    /// <summary>A Meta rejeita parâmetro vazio, com quebra de linha/tab ou 4+ espaços seguidos.</summary>
    internal static string LimparParametro(string? valor)
    {
        var limpo = Espacos.Replace(valor ?? string.Empty, " ").Trim();
        return limpo.Length == 0 ? "-" : limpo;
    }
}
