namespace Estacionamento.Api.Domain.Entities;

public enum StatusReserva
{
    Pendente,
    Confirmada,
    CheckinRealizado,
    CheckoutRealizado,
    Cancelada
}

public enum FormaPagamento
{
    Pix,
    Cartao,
    Dinheiro
}

public enum OrigemReserva
{
    Online,
    Presencial
}

public class Reserva
{
    public int Id { get; set; }

    // Dados do cliente
    public string NomeCliente { get; set; } = string.Empty;
    public string TelefoneCliente { get; set; } = string.Empty;
    public string? CpfCliente { get; set; }

    // Dados do veiculo
    public string? PlacaVeiculo { get; set; }
    public string? MarcaVeiculo { get; set; }
    public string? ModeloVeiculo { get; set; }
    public string? CorVeiculo { get; set; }

    // Reserva
    /// <summary>Pessoas que vêm com o veículo; usado para planejar o traslado/motoristas na saída.</summary>
    public int QtdPessoas { get; set; } = 1;
    public TipoVaga TipoVaga { get; set; }
    public DateTime DataEntrada { get; set; }
    public int QtdDias { get; set; } = 1;
    public DateTime DataSaidaPrevista { get; set; }

    // Valores
    public decimal ValorDiaria { get; set; }
    public decimal ValorTotal { get; set; }
    public decimal DescontoAplicado { get; set; }
    public decimal ValorFinal { get; set; }

    // Traslado
    public bool ComTraslado { get; set; }
    public decimal ValorTraslado { get; set; }

    // Pagamento (na saida)
    public FormaPagamento? FormaPagamento { get; set; }
    public bool Pago { get; set; }
    public DateTime? DataPagamento { get; set; }

    // Status e fluxo
    public StatusReserva Status { get; set; } = StatusReserva.Pendente;
    public OrigemReserva Origem { get; set; } = OrigemReserva.Online;

    /// <summary>
    /// Reserva presencial criada com o dia lotado (autorizada no balcão). Não conta na capacidade de vagas,
    /// para não bloquear nem alterar a disponibilidade das demais reservas.
    /// </summary>
    public bool Excedente { get; set; }
    public DateTime? DataCheckin { get; set; }
    public DateTime? DataCheckout { get; set; }

    public string? Observacoes { get; set; }
    public DateTime DataCriacao { get; set; } = Helpers.DateTimeHelper.AgoraBrasilia();

    // Confirmacao via WhatsApp
    public Guid ConfirmacaoToken { get; set; } = Guid.NewGuid();
    public bool ConfirmadaPeloCliente { get; set; } = false;
    public bool MensagemConfirmacaoEnviada { get; set; } = false;
    public DateTime? DataEnvioConfirmacao { get; set; }
}
