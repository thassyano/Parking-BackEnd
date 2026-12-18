using System.ComponentModel.DataAnnotations;

namespace Estacionamento.Api.Application.DTOs;

public class FiltroMovimentacaoDto
{
    /// <summary>Início do período (inclusive). Aceita data e hora, ex.: 2026-11-19T22:30:00.</summary>
    [Required]
    public DateTime Inicio { get; set; }

    /// <summary>Fim do período (inclusive). Aceita data e hora, ex.: 2026-11-22T23:59:59.</summary>
    [Required]
    public DateTime Fim { get; set; }
}

public class MovimentacaoResponseDto
{
    public DateTime Inicio { get; set; }
    public DateTime Fim { get; set; }

    public int TotalEntradas { get; set; }
    public int TotalSaidas { get; set; }

    /// <summary>Pessoas esperadas nas saídas do período (soma da quantidade de pessoas de cada reserva).</summary>
    public int TotalPessoasSaidas { get; set; }

    /// <summary>Pessoas esperadas nas entradas do período.</summary>
    public int TotalPessoasEntradas { get; set; }

    /// <summary>Reservas com entrada prevista no período, da mais cedo para a mais tarde.</summary>
    public List<MovimentacaoItemDto> Entradas { get; set; } = new();

    /// <summary>Reservas com saída prevista no período, da mais cedo para a mais tarde.</summary>
    public List<MovimentacaoItemDto> Saidas { get; set; } = new();
}

public class MovimentacaoItemDto
{
    public int ReservaId { get; set; }
    public string NomeCliente { get; set; } = string.Empty;
    public string TelefoneCliente { get; set; } = string.Empty;
    public string? PlacaVeiculo { get; set; }
    public string? MarcaVeiculo { get; set; }
    public string? ModeloVeiculo { get; set; }
    public string? CorVeiculo { get; set; }
    public int QtdPessoas { get; set; }
    public string TipoVaga { get; set; } = string.Empty;
    public DateTime DataEntrada { get; set; }
    public DateTime DataSaidaPrevista { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Observacoes { get; set; }
}
