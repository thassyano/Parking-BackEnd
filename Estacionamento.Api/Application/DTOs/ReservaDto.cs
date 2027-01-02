using System.ComponentModel.DataAnnotations;
using Estacionamento.Api.Helpers;

namespace Estacionamento.Api.Application.DTOs;

// === FLUXO ONLINE ===
public class CriarReservaOnlineDto
{
    [Required(ErrorMessage = "O nome é obrigatório")]
    public string NomeCliente { get; set; } = string.Empty;

    [Required(ErrorMessage = "O telefone é obrigatório")]
    [MaxLength(11, ErrorMessage = "Telefone deve ter no máximo 11 caracteres")]
    public string TelefoneCliente { get; set; } = string.Empty;

    public string? CpfCliente { get; set; }

    [Required(ErrorMessage = "A placa é obrigatória")]
    [MaxLength(10, ErrorMessage = "Placa do automóvel deve ter no máximo 10 caracteres")]
    [PlacaVeiculo]
    public string PlacaVeiculo { get; set; } = string.Empty;

    [Required]
    public string TipoVaga { get; set; } = "Coberta";

    [Required]
    public DateTime DataEntrada { get; set; }

    [Required]
    public DateTime DataSaidaPrevista { get; set; }

    [Required]
    [Range(0, 365)]
    public int QtdDias { get; set; } = 1;

    public string? Observacoes { get; set; }

    [Required(ErrorMessage = "A marca do veículo é obrigatória")]
    [MaxLength(50, ErrorMessage = "Marca deve ter no máximo 50 caracteres")]
    public string? MarcaVeiculo { get; set; }

    [Required(ErrorMessage = "O modelo do veículo é obrigatório")]
    [MaxLength(50, ErrorMessage = "Modelo deve ter no máximo 50 caracteres")]
    public string? ModeloVeiculo { get; set; }

    [Required(ErrorMessage = "A cor do veículo é obrigatória")]
    [MaxLength(30, ErrorMessage = "Cor deve ter no máximo 30 caracteres")]
    public string? CorVeiculo { get; set; }

    /// <summary>Quantidade de pessoas que vêm com este veículo (para planejar o traslado/motoristas na saída).</summary>
    [Range(1, 50, ErrorMessage = "A quantidade de pessoas deve ser entre 1 e 50")]
    public int QtdPessoas { get; set; } = 1;
}

// === FLUXO PRESENCIAL ===
public class CriarReservaPresencialDto
{
    [Required(ErrorMessage = "O nome é obrigatório")]
    public string NomeCliente { get; set; } = string.Empty;

    [Required(ErrorMessage = "O telefone é obrigatório")]
    [MaxLength(11, ErrorMessage = "Telefone deve ter no máximo 11 caracteres")]
    public string TelefoneCliente { get; set; } = string.Empty;

    public string? CpfCliente { get; set; }

    [Required(ErrorMessage = "A placa é obrigatória")]
    [MaxLength(10, ErrorMessage = "Placa do veículo deve ter no máximo 10 caracteres")]
    [PlacaVeiculo]
    public string PlacaVeiculo { get; set; } = string.Empty;

    [Required]
    public string TipoVaga { get; set; } = "Coberta";

    [Required]
    public DateTime DataEntrada { get; set; }

    [Required]
    public DateTime DataSaidaPrevista { get; set; }

    [Required]
    [Range(0, 365)]
    public int QtdDias { get; set; } = 1;

    public string? Observacoes { get; set; }

    [Required(ErrorMessage = "A marca do veículo é obrigatória")]
    [MaxLength(50, ErrorMessage = "Marca deve ter no máximo 50 caracteres")]
    public string? MarcaVeiculo { get; set; }

    [Required(ErrorMessage = "O modelo do veículo é obrigatório")]
    [MaxLength(50, ErrorMessage = "Modelo deve ter no máximo 50 caracteres")]
    public string? ModeloVeiculo { get; set; }

    [Required(ErrorMessage = "A cor do veículo é obrigatória")]
    [MaxLength(30, ErrorMessage = "Cor deve ter no máximo 30 caracteres")]
    public string? CorVeiculo { get; set; }

    /// <summary>Quantidade de pessoas que vêm com este veículo (para planejar o traslado/motoristas na saída).</summary>
    [Range(1, 50, ErrorMessage = "A quantidade de pessoas deve ser entre 1 e 50")]
    public int QtdPessoas { get; set; } = 1;

    /// <summary>
    /// Quando true, a reserva é criada como Pendente (sem check-in imediato).
    /// </summary>
    public bool ReservaFutura { get; set; } = false;

    /// <summary>
    /// Confirmação do admin para reservar mesmo sem vagas no dia. Sem ela, o dia lotado responde 409 (SEM_VAGAS).
    /// </summary>
    public bool PermitirExcedente { get; set; } = false;
}

// === Associar placa quando online chega ===
public class AssociarPlacaDto
{
    [Required(ErrorMessage = "A placa é obrigatória")]
    [MaxLength(10)]
    [PlacaVeiculo]
    public string PlacaVeiculo { get; set; } = string.Empty;
}

// === Checkout ===
public class CheckoutDto
{
    [Required(ErrorMessage = "A forma de pagamento é obrigatória")]
    public string FormaPagamento { get; set; } = string.Empty;

    // Cobrar traslado nesta saída (R$ configurável; grátis a partir de N diárias)
    public bool ComTraslado { get; set; } = false;
}

// === Response ===
public class ReservaResponseDto
{
    public int Id { get; set; }
    public string NomeCliente { get; set; } = string.Empty;
    public string TelefoneCliente { get; set; } = string.Empty;
    public string? CpfCliente { get; set; }
    public string? PlacaVeiculo { get; set; }
    public string? MarcaVeiculo { get; set; }
    public string? ModeloVeiculo { get; set; }
    public string? CorVeiculo { get; set; }
    public int QtdPessoas { get; set; }
    public string TipoVaga { get; set; } = string.Empty;
    public DateTime DataEntrada { get; set; }
    public int QtdDias { get; set; }
    public DateTime DataSaidaPrevista { get; set; }
    public decimal ValorDiaria { get; set; }
    public decimal ValorTotal { get; set; }
    public decimal DescontoAplicado { get; set; }
    public decimal ValorFinal { get; set; }
    public bool ComTraslado { get; set; }
    public decimal ValorTraslado { get; set; }
    public string? FormaPagamento { get; set; }
    public bool Pago { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Origem { get; set; } = string.Empty;
    public bool Excedente { get; set; }
    public DateTime? DataCheckin { get; set; }
    public DateTime? DataCheckout { get; set; }
    public string? Observacoes { get; set; }
    public DateTime DataCriacao { get; set; }
    public bool ConfirmadaPeloCliente { get; set; }
    public bool MensagemConfirmacaoEnviada { get; set; }
    public DateTime? DataEnvioConfirmacao { get; set; }
}

public class FiltroReservaDto
{
    public DateTime? DataInicio { get; set; }
    public DateTime? DataFim { get; set; }
    public string? Status { get; set; }
    public string? TipoVaga { get; set; }
    public string? PlacaVeiculo { get; set; }
}

// === FLUXO ONLINE EM LOTE (múltiplos veículos) ===
public class CarroLoteDto
{
    [PlacaVeiculo]
    public string? PlacaVeiculo { get; set; }

    [Required]
    public string TipoVaga { get; set; } = "Coberta";

    [Required]
    public DateTime DataEntrada { get; set; }

    [Required]
    public DateTime DataSaidaPrevista { get; set; }

    [Required]
    [Range(0, 365)]
    public int QtdDias { get; set; } = 1;

    public string? Observacoes { get; set; }

    [Required(ErrorMessage = "A marca do veículo é obrigatória")]
    [MaxLength(50)]
    public string? MarcaVeiculo { get; set; }

    [Required(ErrorMessage = "O modelo do veículo é obrigatório")]
    [MaxLength(50)]
    public string? ModeloVeiculo { get; set; }

    [Required(ErrorMessage = "A cor do veículo é obrigatória")]
    [MaxLength(30)]
    public string? CorVeiculo { get; set; }

    /// <summary>Quantidade de pessoas que vêm com este veículo (para planejar o traslado/motoristas na saída).</summary>
    [Range(1, 50, ErrorMessage = "A quantidade de pessoas deve ser entre 1 e 50")]
    public int QtdPessoas { get; set; } = 1;
}

public class CriarReservaLoteOnlineDto
{
    [Required(ErrorMessage = "O nome é obrigatório")]
    public string NomeCliente { get; set; } = string.Empty;

    [Required(ErrorMessage = "O telefone é obrigatório")]
    public string TelefoneCliente { get; set; } = string.Empty;

    public string? CpfCliente { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "Informe pelo menos um veículo")]
    public List<CarroLoteDto> Carros { get; set; } = new();
}

public class ReservaLoteResponseDto
{
    public List<ReservaResponseDto> Reservas { get; set; } = new();
    public int TotalReservas { get; set; }
    public decimal ValorTotalGeral { get; set; }
}

// === FLUXO PRESENCIAL EM LOTE (múltiplos veículos) ===
public class CarroPresencialLoteDto
{
    [Required(ErrorMessage = "A placa é obrigatória")]
    [MaxLength(10)]
    [PlacaVeiculo]
    public string PlacaVeiculo { get; set; } = string.Empty;

    [Required]
    public string TipoVaga { get; set; } = "Coberta";

    [Required]
    public DateTime DataEntrada { get; set; }

    [Required]
    public DateTime DataSaidaPrevista { get; set; }

    [Required]
    [Range(0, 365)]
    public int QtdDias { get; set; } = 1;

    public string? Observacoes { get; set; }

    [Required(ErrorMessage = "A marca do veículo é obrigatória")]
    [MaxLength(50)]
    public string? MarcaVeiculo { get; set; }

    [Required(ErrorMessage = "O modelo do veículo é obrigatório")]
    [MaxLength(50)]
    public string? ModeloVeiculo { get; set; }

    [Required(ErrorMessage = "A cor do veículo é obrigatória")]
    [MaxLength(30)]
    public string? CorVeiculo { get; set; }

    /// <summary>Quantidade de pessoas que vêm com este veículo (para planejar o traslado/motoristas na saída).</summary>
    [Range(1, 50, ErrorMessage = "A quantidade de pessoas deve ser entre 1 e 50")]
    public int QtdPessoas { get; set; } = 1;
}

public class CriarReservaLotePresencialDto
{
    [Required(ErrorMessage = "O nome é obrigatório")]
    public string NomeCliente { get; set; } = string.Empty;

    [Required(ErrorMessage = "O telefone é obrigatório")]
    public string TelefoneCliente { get; set; } = string.Empty;

    public string? CpfCliente { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "Informe pelo menos um veículo")]
    public List<CarroPresencialLoteDto> Carros { get; set; } = new();

    /// <summary>Confirmação do admin para reservar mesmo sem vagas (vale para todos os veículos do lote).</summary>
    public bool PermitirExcedente { get; set; } = false;
}

// === Editar marca/modelo/cor (qualquer perfil de admin) ===
public class AtualizarDadosVeiculoDto
{
    [Required(ErrorMessage = "A marca do veículo é obrigatória")]
    [MaxLength(50, ErrorMessage = "Marca deve ter no máximo 50 caracteres")]
    public string? MarcaVeiculo { get; set; }

    [Required(ErrorMessage = "O modelo do veículo é obrigatório")]
    [MaxLength(50, ErrorMessage = "Modelo deve ter no máximo 50 caracteres")]
    public string? ModeloVeiculo { get; set; }

    [Required(ErrorMessage = "A cor do veículo é obrigatória")]
    [MaxLength(30, ErrorMessage = "Cor deve ter no máximo 30 caracteres")]
    public string? CorVeiculo { get; set; }
}

// === Prévia do check-out (não grava nada) ===
public class PreviaCheckoutDto
{
    public DateTime DataEntrada { get; set; }
    public DateTime DataSaida { get; set; }
    public string Permanencia { get; set; } = string.Empty;
    public string FormaPagamento { get; set; } = string.Empty;
    public int DiariasCompletas { get; set; }
    /// <summary>Diárias cheias cobradas (as de 24h + o parcial a partir de 12h). É a base do desconto Pix/Dinheiro.</summary>
    public int DiariasCobradas { get; set; }
    public decimal ValorEstadia { get; set; }
    public decimal ValorHorasAdicionais { get; set; }
    public decimal DescontoPixDinheiroPorDia { get; set; }
    public decimal Desconto { get; set; }
    public bool ComTraslado { get; set; }
    public bool TrasladoGratis { get; set; }
    public decimal ValorTraslado { get; set; }
    public decimal ValorTotal { get; set; }
    public decimal ValorFinal { get; set; }
}

// === Corrigir a forma de pagamento depois do check-out ===
public class AlterarFormaPagamentoDto
{
    [Required(ErrorMessage = "A forma de pagamento é obrigatória")]
    public string FormaPagamento { get; set; } = string.Empty;

    /// <summary>Quando informado, também liga/desliga a cobrança de traslado. Nulo = mantém.</summary>
    public bool? ComTraslado { get; set; }
}

// === Reserva repetida (mesma placa e período) ===
public class ConflitoPlacaDto
{
    public int Id { get; set; }
    public string PlacaVeiculo { get; set; } = string.Empty;
    public DateTime DataEntrada { get; set; }
    public DateTime DataSaidaPrevista { get; set; }
    public string Status { get; set; } = string.Empty;
    public string TipoVaga { get; set; } = string.Empty;
    public bool PodeAtualizar { get; set; }
}

public class AlterarReservaAdminDto
{
    /// <summary>Opcional: nova entrada. Nulo = mantém a atual.</summary>
    public DateTime? DataEntrada { get; set; }

    [Required]
    public DateTime DataSaidaPrevista { get; set; }

    /// <summary>Opcional: novo tipo de vaga. Nulo = mantém o atual.</summary>
    public string? TipoVaga { get; set; }
}

public class AlterarReservaClienteDto
{
    public DateTime? DataEntrada { get; set; }

    [Required]
    public DateTime DataSaidaPrevista { get; set; }

    public string? TipoVaga { get; set; }

    [Required(ErrorMessage = "A placa é obrigatória")]
    [MaxLength(10)]
    public string PlacaVeiculo { get; set; } = string.Empty;

    [Required(ErrorMessage = "O telefone é obrigatório")]
    public string TelefoneCliente { get; set; } = string.Empty;
}

// === Admin: edição completa da reserva ===
/// <summary>
/// Edição completa feita pelo admin. Nome, telefone, veículo e observações sempre são enviados por inteiro;
/// <c>TipoVaga</c>, <c>DataEntrada</c> e <c>DataSaidaPrevista</c> são opcionais (nulo = mantém o valor atual).
/// </summary>
public class EditarReservaAdminDto
{
    [Required(ErrorMessage = "O nome é obrigatório")]
    [MaxLength(100, ErrorMessage = "Nome deve ter no máximo 100 caracteres")]
    public string NomeCliente { get; set; } = string.Empty;

    [Required(ErrorMessage = "O telefone é obrigatório")]
    [MaxLength(20, ErrorMessage = "Telefone deve ter no máximo 20 caracteres")]
    public string TelefoneCliente { get; set; } = string.Empty;

    [MaxLength(14, ErrorMessage = "CPF deve ter no máximo 14 caracteres")]
    public string? CpfCliente { get; set; }

    [MaxLength(10, ErrorMessage = "Placa do veículo deve ter no máximo 10 caracteres")]
    [PlacaVeiculo]
    public string? PlacaVeiculo { get; set; }

    [Required(ErrorMessage = "A marca do veículo é obrigatória")]
    [MaxLength(50, ErrorMessage = "Marca deve ter no máximo 50 caracteres")]
    public string? MarcaVeiculo { get; set; }

    [Required(ErrorMessage = "O modelo do veículo é obrigatório")]
    [MaxLength(50, ErrorMessage = "Modelo deve ter no máximo 50 caracteres")]
    public string? ModeloVeiculo { get; set; }

    [Required(ErrorMessage = "A cor do veículo é obrigatória")]
    [MaxLength(30, ErrorMessage = "Cor deve ter no máximo 30 caracteres")]
    public string? CorVeiculo { get; set; }

    /// <summary>Opcional: quantidade de pessoas. Nulo = mantém.</summary>
    [Range(1, 50, ErrorMessage = "A quantidade de pessoas deve ser entre 1 e 50")]
    public int? QtdPessoas { get; set; }

    [MaxLength(500, ErrorMessage = "Observações devem ter no máximo 500 caracteres")]
    public string? Observacoes { get; set; }

    /// <summary>Opcional: novo tipo de vaga (Coberta/Descoberta). Nulo = mantém.</summary>
    public string? TipoVaga { get; set; }

    /// <summary>Opcional: nova entrada. Nulo = mantém.</summary>
    public DateTime? DataEntrada { get; set; }

    /// <summary>Opcional: nova saída prevista. Nulo = mantém.</summary>
    public DateTime? DataSaidaPrevista { get; set; }

    /// <summary>
    /// Confirmação do admin para trocar vaga/período mesmo sem vagas. Sem ela, o dia lotado responde 409 (SEM_VAGAS).
    /// </summary>
    public bool PermitirExcedente { get; set; } = false;
}

// === Cliente: "Já tenho uma reserva" ===
/// <summary>Identificação do cliente sem login: placa + telefone cadastrados na reserva.</summary>
public class ConsultaReservaClienteDto
{
    [Required(ErrorMessage = "A placa é obrigatória")]
    [MaxLength(10)]
    public string PlacaVeiculo { get; set; } = string.Empty;

    [Required(ErrorMessage = "O telefone é obrigatório")]
    [MaxLength(20)]
    public string TelefoneCliente { get; set; } = string.Empty;
}

/// <summary>Resumo de uma reserva para o próprio cliente, sem dados pessoais (nome, CPF, telefone).</summary>
public class ReservaClienteResumoDto
{
    public int Id { get; set; }
    public string PlacaVeiculo { get; set; } = string.Empty;
    public string? MarcaVeiculo { get; set; }
    public string? ModeloVeiculo { get; set; }
    public string? CorVeiculo { get; set; }
    public string TipoVaga { get; set; } = string.Empty;
    public DateTime DataEntrada { get; set; }
    public DateTime DataSaidaPrevista { get; set; }
    public decimal ValorTotal { get; set; }
    public string Status { get; set; } = string.Empty;

    /// <summary>Verdadeiro enquanto ainda dá tempo de o cliente alterar sozinho.</summary>
    public bool PodeAlterar { get; set; }

    /// <summary>Último momento em que o cliente pode alterar (entrada menos a antecedência exigida).</summary>
    public DateTime LimiteAlteracao { get; set; }

    /// <summary>Quando não pode alterar: texto pronto para exibir ao cliente.</summary>
    public string? MotivoBloqueio { get; set; }
}

/// <summary>Alteração feita pelo próprio cliente: veículo (marca/modelo/cor) e tipo de vaga.</summary>
public class AlterarDadosClienteDto
{
    [Required(ErrorMessage = "A placa é obrigatória")]
    [MaxLength(10)]
    public string PlacaVeiculo { get; set; } = string.Empty;

    [Required(ErrorMessage = "O telefone é obrigatório")]
    [MaxLength(20)]
    public string TelefoneCliente { get; set; } = string.Empty;

    [Required(ErrorMessage = "A marca do veículo é obrigatória")]
    [MaxLength(50, ErrorMessage = "Marca deve ter no máximo 50 caracteres")]
    public string? MarcaVeiculo { get; set; }

    [Required(ErrorMessage = "O modelo do veículo é obrigatório")]
    [MaxLength(50, ErrorMessage = "Modelo deve ter no máximo 50 caracteres")]
    public string? ModeloVeiculo { get; set; }

    [Required(ErrorMessage = "A cor do veículo é obrigatória")]
    [MaxLength(30, ErrorMessage = "Cor deve ter no máximo 30 caracteres")]
    public string? CorVeiculo { get; set; }

    /// <summary>Opcional: novo tipo de vaga. Nulo = mantém.</summary>
    public string? TipoVaga { get; set; }
}
