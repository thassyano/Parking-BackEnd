using Estacionamento.Api.Application.DTOs;
using Estacionamento.Api.Domain.Entities;
using Estacionamento.Api.Infrastructure.Repositories;

namespace Estacionamento.Api.Application.Services;

public interface IWhatsAppService
{
    Task<WhatsAppRedirectDto> GerarLinkAsync(int reservaId);
    Task<WhatsAppRedirectDto> GerarLinkLoteAsync(List<int> reservaIds);
    Task<WhatsAppRedirectDto> GerarLinkAlteracaoAsync(int reservaId);
    Task<WhatsAppRedirectDto> GerarLinkAlteracaoLoteAsync(List<int> reservaIds);
}

public class WhatsAppService : IWhatsAppService
{
    private readonly IReservaRepository _reservaRepository;
    private readonly IConfiguracaoRepository _configuracaoRepository;

    public WhatsAppService(
        IReservaRepository reservaRepository,
        IConfiguracaoRepository configuracaoRepository)
    {
        _reservaRepository = reservaRepository;
        _configuracaoRepository = configuracaoRepository;
    }

    /// <summary>
    /// Número do wa.me: só dígitos e com DDI. Telefone brasileiro salvo sem o 55 (ex.: "(61) 99572-9976")
    /// geraria um link para outro país, e a mensagem nunca chegaria ao estacionamento.
    /// </summary>
    internal static string NormalizarTelefoneWaMe(string telefone)
    {
        var digits = new string(telefone.Where(char.IsDigit).ToArray());
        return digits.Length is 10 or 11 ? "55" + digits : digits;
    }

    internal static string? FormatarTelefoneInternacional(string telefone)
    {
        var digits = new string(telefone.Where(char.IsDigit).ToArray());

        if (string.IsNullOrEmpty(digits)) return null;

        // Se já começa com 55 e tem 12-13 dígitos, está correto
        if (digits.StartsWith("55") && digits.Length >= 12)
            return digits;

        // 10 ou 11 dígitos = número brasileiro sem código do país
        if (digits.Length is 10 or 11)
            return "55" + digits;

        return null;
    }

    public async Task<WhatsAppRedirectDto> GerarLinkAsync(int reservaId)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(reservaId)
            ?? throw new InvalidOperationException("Reserva não encontrada");

        var config = await _configuracaoRepository.ObterAsync()
            ?? throw new InvalidOperationException("Configuração do estacionamento não encontrada");

        if (string.IsNullOrEmpty(config.TelefoneWhatsApp))
            throw new InvalidOperationException("Telefone WhatsApp não configurado");

        var template = config.MensagemWhatsApp
            ?? "Olá! Fiz uma reserva no estacionamento.\n\nID: {id}\nNome: {nome}\nPlaca: {placa}\nEntrada: {entrada}\nHorário entrada: {horarioEntrada}\nSaída prevista: {saida}\nTipo: {tipo}\nDias: {dias}\nValor diária: R$ {valorDiaria}\n";

        var mensagem = template
            .Replace("{id}", reserva.Id.ToString())
            .Replace("{nome}", reserva.NomeCliente)
            .Replace("{placa}", reserva.PlacaVeiculo)
            .Replace("{entrada}", reserva.DataEntrada.ToString("dd/MM/yyyy"))
            .Replace("{horarioEntrada}", reserva.DataEntrada.ToShortTimeString())
            .Replace("{saida}", reserva.DataSaidaPrevista.ToString("dd/MM/yyyy"))
            .Replace("{tipo}", reserva.TipoVaga.ToString())
            .Replace("{dias}", reserva.QtdDias.ToString())
            .Replace("{valorDiaria}", reserva.ValorDiaria.ToString("N2"))
            .Replace("{valorTotal}", reserva.ValorTotal.ToString("N2"));

        var telefoneFormatado = NormalizarTelefoneWaMe(config.TelefoneWhatsApp);

        var url = $"https://wa.me/{telefoneFormatado}?text={Uri.EscapeDataString(mensagem)}";

        return new WhatsAppRedirectDto
        {
            Url = url,
            Mensagem = mensagem,
            TelefoneEstacionamento = config.TelefoneWhatsApp
        };
    }

    public async Task<WhatsAppRedirectDto> GerarLinkLoteAsync(List<int> reservaIds)
    {
        var config = await _configuracaoRepository.ObterAsync()
            ?? throw new InvalidOperationException("Configuração do estacionamento não encontrada");

        if (string.IsNullOrEmpty(config.TelefoneWhatsApp))
            throw new InvalidOperationException("Telefone WhatsApp não configurado");

        var template = config.MensagemWhatsApp
            ?? "Olá! Fiz uma reserva no estacionamento.\n\nID: {id}\nNome: {nome}\nPlaca: {placa}\nEntrada: {entrada}\nHorário entrada: {horarioEntrada}\nSaída prevista: {saida}\nTipo: {tipo}\nDias: {dias}\nValor diária: R$ {valorDiaria}\n";

        var blocos = new List<string>();
        decimal valorTotalGeral = 0;
        string nomeCliente = "";

        for (int i = 0; i < reservaIds.Count; i++)
        {
            var reserva = await _reservaRepository.ObterPorIdAsync(reservaIds[i])
                ?? throw new InvalidOperationException($"Reserva {reservaIds[i]} não encontrada");

            if (i == 0) nomeCliente = reserva.NomeCliente;
            valorTotalGeral += reserva.ValorTotal;

            var bloco = template
                .Replace("{id}", reserva.Id.ToString())
                .Replace("{nome}", reserva.NomeCliente)
                .Replace("{placa}", reserva.PlacaVeiculo ?? "-")
                .Replace("{entrada}", reserva.DataEntrada.ToString("dd/MM/yyyy"))
                .Replace("{horarioEntrada}", reserva.DataEntrada.ToShortTimeString())
                .Replace("{saida}", reserva.DataSaidaPrevista.ToString("dd/MM/yyyy"))
                .Replace("{tipo}", reserva.TipoVaga.ToString())
                .Replace("{dias}", reserva.QtdDias.ToString())
                .Replace("{valorDiaria}", reserva.ValorDiaria.ToString("N2"))
                .Replace("{valorTotal}", reserva.ValorTotal.ToString("N2"));

            blocos.Add($"🚗 Veículo {i + 1}\n{bloco}");
        }

        var cabecalho = $"Olá! Fiz uma reserva para {reservaIds.Count} veículos.\nNome: {nomeCliente}\n";
        var rodape = $"\n💰 Valor total geral: R$ {valorTotalGeral:N2}";
        var mensagem = cabecalho + "\n" + string.Join("\n\n---\n\n", blocos) + rodape;

        var telefoneFormatado = NormalizarTelefoneWaMe(config.TelefoneWhatsApp);

        var url = $"https://wa.me/{telefoneFormatado}?text={Uri.EscapeDataString(mensagem)}";

        return new WhatsAppRedirectDto
        {
            Url = url,
            Mensagem = mensagem,
            TelefoneEstacionamento = config.TelefoneWhatsApp
        };
    }

    /// <summary>Link do WhatsApp avisando que uma reserva existente teve o período alterado.</summary>
    public Task<WhatsAppRedirectDto> GerarLinkAlteracaoAsync(int reservaId) =>
        GerarLinkAlteracaoLoteAsync(new List<int> { reservaId });

    public async Task<WhatsAppRedirectDto> GerarLinkAlteracaoLoteAsync(List<int> reservaIds)
    {
        var config = await _configuracaoRepository.ObterAsync()
            ?? throw new InvalidOperationException("Configuração do estacionamento não encontrada");

        if (string.IsNullOrEmpty(config.TelefoneWhatsApp))
            throw new InvalidOperationException("Telefone WhatsApp não configurado");

        var blocos = new List<string>();
        foreach (var id in reservaIds)
        {
            var r = await _reservaRepository.ObterPorIdAsync(id)
                ?? throw new InvalidOperationException($"Reserva {id} não encontrada");

            var veiculo = string.Join(" ", new[] { r.MarcaVeiculo, r.ModeloVeiculo }.Where(v => !string.IsNullOrWhiteSpace(v)));
            if (!string.IsNullOrWhiteSpace(r.CorVeiculo))
                veiculo = string.IsNullOrEmpty(veiculo) ? r.CorVeiculo : $"{veiculo} ({r.CorVeiculo})";

            blocos.Add(
                $"ID: {r.Id}\n" +
                $"Placa: {r.PlacaVeiculo ?? "-"}\n" +
                (string.IsNullOrEmpty(veiculo) ? string.Empty : $"Veículo: {veiculo}\n") +
                $"Nova entrada: {r.DataEntrada:dd/MM/yyyy HH:mm}\n" +
                $"Nova saída prevista: {r.DataSaidaPrevista:dd/MM/yyyy HH:mm}\n" +
                $"Tipo: {r.TipoVaga}\n" +
                $"Valor previsto: R$ {r.ValorTotal:N2}");
        }

        var cabecalho = reservaIds.Count == 1
            ? "Olá! Atualizei minha reserva no estacionamento (a anterior foi substituída por esta).\n\n"
            : "Olá! Atualizei minhas reservas no estacionamento (as anteriores foram substituídas por estas).\n\n";
        var mensagem = cabecalho + string.Join("\n\n---\n\n", blocos);

        var telefoneFormatado = NormalizarTelefoneWaMe(config.TelefoneWhatsApp);

        return new WhatsAppRedirectDto
        {
            Url = $"https://wa.me/{telefoneFormatado}?text={Uri.EscapeDataString(mensagem)}",
            Mensagem = mensagem,
            TelefoneEstacionamento = config.TelefoneWhatsApp
        };
    }
}
