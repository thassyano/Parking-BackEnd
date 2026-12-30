using System.ComponentModel.DataAnnotations;

namespace Estacionamento.Api.Application.DTOs;

public class FiltroFechamentoCaixaDto
{
    [Required]
    public DateTime DataInicio { get; set; }

    [Required]
    public DateTime DataFim { get; set; }
}

public class FechamentoCaixaResponseDto
{
    public DateTime DataInicio { get; set; }
    public DateTime DataFim { get; set; }

    public int TotalReservas { get; set; }
    public int ReservasPagas { get; set; }
    public int ReservasCanceladas { get; set; }
    public int ReservasPendentes { get; set; }
    public int CheckinsRealizados { get; set; }

    public decimal ReceitaTotal { get; set; }
    public decimal ReceitaPix { get; set; }
    public decimal ReceitaCartao { get; set; }
    public decimal ReceitaDinheiro { get; set; }

    public int VagasCobertas { get; set; }
    public int VagasDescobertas { get; set; }

    /// <summary>Entradas do período (previstas ou com check-in).</summary>
    public List<ReservaResumoCaixaDto> Reservas { get; set; } = new();
    /// <summary>Check-outs pagos no período; é a base da receita.</summary>
    public List<ReservaResumoCaixaDto> Saidas { get; set; } = new();
}

public class ReservaResumoCaixaDto
{
    public int ReservaId { get; set; }
    public string NomeCliente { get; set; } = string.Empty;
    public string TelefoneCliente { get; set; } = string.Empty;
    public string? PlacaVeiculo { get; set; }
    public string TipoVaga { get; set; } = string.Empty;
    public DateTime DataEntrada { get; set; }
    public DateTime? DataCheckin { get; set; }
    public DateTime? DataPagamento { get; set; }
    public int QtdDias { get; set; }
    public decimal ValorFinal { get; set; }
    public string? FormaPagamento { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool Pago { get; set; }
}
