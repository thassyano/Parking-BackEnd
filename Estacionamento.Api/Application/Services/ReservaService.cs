using Estacionamento.Api.Application.DTOs;
using Estacionamento.Api.Domain.Entities;
using Estacionamento.Api.Helpers;
using Estacionamento.Api.Infrastructure.Repositories;

namespace Estacionamento.Api.Application.Services;

public interface IReservaService
{
    Task<ReservaResponseDto> CriarOnlineAsync(CriarReservaOnlineDto dto);
    Task<ReservaLoteResponseDto> CriarOnlineLoteAsync(CriarReservaLoteOnlineDto dto);
    Task<ReservaResponseDto> CriarPresencialAsync(CriarReservaPresencialDto dto);
    Task<ReservaLoteResponseDto> CriarPresencialLoteAsync(CriarReservaLotePresencialDto dto);
    Task<IEnumerable<ReservaResponseDto>> ObterTodasAsync();
    Task<ReservaResponseDto?> ObterPorIdAsync(int id);
    Task<IEnumerable<ReservaResponseDto>> FiltrarAsync(FiltroReservaDto filtro);
    Task<ReservaResponseDto?> AssociarPlacaAsync(int id, AssociarPlacaDto dto);
    Task<ReservaResponseDto?> CheckinAsync(int id);
    Task<ReservaResponseDto?> CheckoutAsync(int id, CheckoutDto dto);
    Task<ReservaResponseDto?> CancelarAsync(int id);
    Task<CupomEntradaDto?> GerarCupomEntradaAsync(int id);
    Task<CupomSaidaDto?> GerarCupomSaidaAsync(int id);
    Task<PreviaCheckoutDto?> PreviaCheckoutAsync(int id, string formaPagamento, bool comTraslado);
    Task<ReservaResponseDto?> AlterarFormaPagamentoAsync(int id, AlterarFormaPagamentoDto dto);
    Task<ReservaResponseDto?> AtualizarDadosVeiculoAsync(int id, AtualizarDadosVeiculoDto dto);
    Task<ConflitoPlacaDto?> VerificarConflitoAsync(string placa, DateTime dataEntrada, DateTime dataSaidaPrevista);
    Task<ReservaResponseDto?> AlterarAdminAsync(int id, AlterarReservaAdminDto dto);
    Task<ReservaResponseDto?> AlterarClienteAsync(int id, AlterarReservaClienteDto dto);
    Task<ReservaResponseDto?> EditarAdminAsync(int id, EditarReservaAdminDto dto);
    Task<IReadOnlyList<ReservaClienteResumoDto>> ConsultarClienteAsync(ConsultaReservaClienteDto dto);
    Task<ReservaResponseDto?> AlterarDadosClienteAsync(int id, AlterarDadosClienteDto dto);
}

public class ReservaService : IReservaService
{
    private readonly IReservaRepository _reservaRepository;
    private readonly IPrecoRepository _precoRepository;
    private readonly IConfiguracaoRepository _configuracaoRepository;
    private readonly IBloqueioReservaRepository _bloqueioRepository;

    public ReservaService(
        IReservaRepository reservaRepository,
        IPrecoRepository precoRepository,
        IConfiguracaoRepository configuracaoRepository,
        IBloqueioReservaRepository bloqueioRepository)
    {
        _reservaRepository = reservaRepository;
        _precoRepository = precoRepository;
        _configuracaoRepository = configuracaoRepository;
        _bloqueioRepository = bloqueioRepository;
    }

    public async Task<ReservaResponseDto> CriarOnlineAsync(CriarReservaOnlineDto dto)
    {
        var tipoVaga = Enum.Parse<TipoVaga>(dto.TipoVaga, true);
        var preco = await _precoRepository.ObterAtivoAsync(tipoVaga)
            ?? throw new InvalidOperationException($"Nenhum preço ativo para vaga {dto.TipoVaga}");

        // Valor previsto: diarias cheias (blocos de 24h) + valor fixo da faixa do periodo parcial
        var estadia = CalculadoraEstadia.Calcular(
            dto.DataEntrada, dto.DataSaidaPrevista,
            preco.ValorHorasAdicionaisAte6h, preco.ValorHorasAdicionaisAte12h, preco.ValorDiaria);

        await VerificarBloqueioAsync(dto.DataEntrada, dto.DataSaidaPrevista, tipoVaga);
        await VerificarDisponibilidadeAsync(tipoVaga, dto.DataEntrada, estadia.DiariasCobradas);

        var reserva = new Reserva
        {
            NomeCliente = dto.NomeCliente,
            TelefoneCliente = dto.TelefoneCliente,
            CpfCliente = dto.CpfCliente,
            PlacaVeiculo = PlacaHelper.Normalizar(dto.PlacaVeiculo),
            MarcaVeiculo = NormalizarTexto(dto.MarcaVeiculo),
            ModeloVeiculo = NormalizarTexto(dto.ModeloVeiculo),
            CorVeiculo = NormalizarTexto(dto.CorVeiculo),
            QtdPessoas = dto.QtdPessoas,
            TipoVaga = tipoVaga,
            DataEntrada = dto.DataEntrada,
            QtdDias = estadia.DiariasCompletas,
            DataSaidaPrevista = dto.DataSaidaPrevista,
            ValorDiaria = preco.ValorDiaria,
            ValorTotal = estadia.ValorEstadia,
            ValorFinal = estadia.ValorEstadia,
            Origem = OrigemReserva.Online,
            Status = StatusReserva.Pendente,
            Observacoes = dto.Observacoes
        };

        var criada = await _reservaRepository.CriarAsync(reserva);
        return MapToResponse(criada);
    }

    public async Task<ReservaLoteResponseDto> CriarOnlineLoteAsync(CriarReservaLoteOnlineDto dto)
    {
        // Valida placas antes de persistir qualquer registro
        for (int i = 0; i < dto.Carros.Count; i++)
        {
            var placa = dto.Carros[i].PlacaVeiculo;
            if (!string.IsNullOrEmpty(placa) && placa.Length > 10)
                throw new InvalidOperationException($"A placa do veículo {i + 1} não pode ter mais de 10 caracteres");
            if (!string.IsNullOrEmpty(placa) && !PlacaHelper.EhValida(placa))
                throw new InvalidOperationException($"Placa do veículo {i + 1} inválida. Use só letras e números, sem espaço ou caractere especial");
        }

        // Confere o bloqueio de todos os carros antes de gravar qualquer um (tudo ou nada)
        foreach (var carro in dto.Carros)
        {
            // Tipo inválido não barra aqui: a criação do carro responde o erro de sempre
            TipoVaga? tipoDoCarro = Enum.TryParse<TipoVaga>(carro.TipoVaga, true, out var tipo) ? tipo : null;
            await VerificarBloqueioAsync(carro.DataEntrada, carro.DataSaidaPrevista, tipoDoCarro);
        }

        var criadas = new List<ReservaResponseDto>();

        foreach (var carro in dto.Carros)
        {
            var reservaDto = new CriarReservaOnlineDto
            {
                NomeCliente = dto.NomeCliente,
                TelefoneCliente = dto.TelefoneCliente,
                CpfCliente = dto.CpfCliente,
                PlacaVeiculo = carro.PlacaVeiculo ?? string.Empty,
                MarcaVeiculo = carro.MarcaVeiculo,
                ModeloVeiculo = carro.ModeloVeiculo,
                CorVeiculo = carro.CorVeiculo,
                QtdPessoas = carro.QtdPessoas,
                TipoVaga = carro.TipoVaga,
                DataEntrada = carro.DataEntrada,
                DataSaidaPrevista = carro.DataSaidaPrevista,
                QtdDias = carro.QtdDias,
                Observacoes = carro.Observacoes
            };

            var reserva = await CriarOnlineAsync(reservaDto);
            criadas.Add(reserva);
        }

        return new ReservaLoteResponseDto
        {
            Reservas = criadas,
            TotalReservas = criadas.Count,
            ValorTotalGeral = criadas.Sum(r => r.ValorTotal)
        };
    }

    public async Task<ReservaResponseDto> CriarPresencialAsync(CriarReservaPresencialDto dto)
    {
        var tipoVaga = Enum.Parse<TipoVaga>(dto.TipoVaga, true);
        var preco = await _precoRepository.ObterAtivoAsync(tipoVaga)
            ?? throw new InvalidOperationException($"Nenhum preço ativo para vaga {dto.TipoVaga}");

        // Valor previsto: diarias cheias (blocos de 24h) + valor fixo da faixa do periodo parcial
        var estadia = CalculadoraEstadia.Calcular(
            dto.DataEntrada, dto.DataSaidaPrevista,
            preco.ValorHorasAdicionaisAte6h, preco.ValorHorasAdicionaisAte12h, preco.ValorDiaria);

        // Dia lotado: o admin precisa confirmar (PermitirExcedente). Sem confirmação, responde 409 SEM_VAGAS.
        var faltaDeVaga = await ObterFaltaDeVagaAsync(tipoVaga, dto.DataEntrada, estadia.DiariasCobradas);
        if (faltaDeVaga != null && !dto.PermitirExcedente)
            throw new SemVagasException(faltaDeVaga);

        var reserva = new Reserva
        {
            NomeCliente = dto.NomeCliente,
            TelefoneCliente = dto.TelefoneCliente,
            CpfCliente = dto.CpfCliente,
            PlacaVeiculo = PlacaHelper.Normalizar(dto.PlacaVeiculo),
            MarcaVeiculo = NormalizarTexto(dto.MarcaVeiculo),
            ModeloVeiculo = NormalizarTexto(dto.ModeloVeiculo),
            CorVeiculo = NormalizarTexto(dto.CorVeiculo),
            QtdPessoas = dto.QtdPessoas,
            TipoVaga = tipoVaga,
            DataEntrada = dto.DataEntrada,
            QtdDias = estadia.DiariasCompletas,
            DataSaidaPrevista = dto.DataSaidaPrevista,
            ValorDiaria = preco.ValorDiaria,
            ValorTotal = estadia.ValorEstadia,
            ValorFinal = estadia.ValorEstadia,
            Origem = OrigemReserva.Presencial,
            Excedente = faltaDeVaga != null,
            Status = dto.ReservaFutura ? StatusReserva.Pendente : StatusReserva.CheckinRealizado,
            DataCheckin = dto.ReservaFutura ? null : DateTimeHelper.AgoraBrasilia(),
            Observacoes = dto.Observacoes
        };

        var criada = await _reservaRepository.CriarAsync(reserva);
        return MapToResponse(criada);
    }

    public async Task<ReservaLoteResponseDto> CriarPresencialLoteAsync(CriarReservaLotePresencialDto dto)
    {
        for (int i = 0; i < dto.Carros.Count; i++)
        {
            var placa = dto.Carros[i].PlacaVeiculo;
            if (!string.IsNullOrEmpty(placa) && placa.Length > 10)
                throw new InvalidOperationException($"A placa do veículo {i + 1} não pode ter mais de 10 caracteres");
            if (!string.IsNullOrEmpty(placa) && !PlacaHelper.EhValida(placa))
                throw new InvalidOperationException($"Placa do veículo {i + 1} inválida. Use só letras e números, sem espaço ou caractere especial");
        }

        // Valida todos os veículos antes de gravar qualquer um: se faltar vaga e o admin ainda não confirmou,
        // nada é criado (o reenvio com a confirmação não duplica os carros que já couberiam).
        if (!dto.PermitirExcedente)
        {
            var faltas = await ObterFaltasDeVagaLotePresencialAsync(dto.Carros);
            if (faltas.Count > 0)
                throw new SemVagasException(string.Join(" ", faltas));
        }

        var criadas = new List<ReservaResponseDto>();

        foreach (var carro in dto.Carros)
        {
            var reservaDto = new CriarReservaPresencialDto
            {
                PermitirExcedente = dto.PermitirExcedente,
                NomeCliente = dto.NomeCliente,
                TelefoneCliente = dto.TelefoneCliente,
                CpfCliente = dto.CpfCliente,
                PlacaVeiculo = carro.PlacaVeiculo,
                MarcaVeiculo = carro.MarcaVeiculo,
                ModeloVeiculo = carro.ModeloVeiculo,
                CorVeiculo = carro.CorVeiculo,
                QtdPessoas = carro.QtdPessoas,
                TipoVaga = carro.TipoVaga,
                DataEntrada = carro.DataEntrada,
                DataSaidaPrevista = carro.DataSaidaPrevista,
                QtdDias = carro.QtdDias,
                Observacoes = carro.Observacoes
            };

            var reserva = await CriarPresencialAsync(reservaDto);
            criadas.Add(reserva);
        }

        return new ReservaLoteResponseDto
        {
            Reservas = criadas,
            TotalReservas = criadas.Count,
            ValorTotalGeral = criadas.Sum(r => r.ValorTotal)
        };
    }

    public async Task<IEnumerable<ReservaResponseDto>> ObterTodasAsync()
    {
        var reservas = await _reservaRepository.ObterTodasAsync();
        return reservas.Select(MapToResponse);
    }

    public async Task<ReservaResponseDto?> ObterPorIdAsync(int id)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        return reserva == null ? null : MapToResponse(reserva);
    }

    public async Task<IEnumerable<ReservaResponseDto>> FiltrarAsync(FiltroReservaDto filtro)
    {
        StatusReserva? status = null;
        if (!string.IsNullOrEmpty(filtro.Status))
            status = Enum.Parse<StatusReserva>(filtro.Status, true);

        TipoVaga? tipoVaga = null;
        if (!string.IsNullOrEmpty(filtro.TipoVaga))
            tipoVaga = Enum.Parse<TipoVaga>(filtro.TipoVaga, true);

        var reservas = await _reservaRepository.ObterFiltradoAsync(
            filtro.DataInicio, filtro.DataFim, status, tipoVaga, filtro.PlacaVeiculo);

        return reservas.Select(MapToResponse);
    }

    public async Task<ReservaResponseDto?> AssociarPlacaAsync(int id, AssociarPlacaDto dto)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        reserva.PlacaVeiculo = PlacaHelper.Normalizar(dto.PlacaVeiculo);

        await _reservaRepository.AtualizarAsync(reserva);
        return MapToResponse(reserva);
    }

    public async Task<ReservaResponseDto?> CheckinAsync(int id)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        if (string.IsNullOrEmpty(reserva.PlacaVeiculo))
            throw new InvalidOperationException("Associe a placa do veículo antes de fazer check-in");

        if (reserva.Status != StatusReserva.Pendente && reserva.Status != StatusReserva.Confirmada)
            throw new InvalidOperationException("Reserva não pode fazer check-in no status atual");

        reserva.Status = StatusReserva.CheckinRealizado;
        reserva.DataCheckin = DateTimeHelper.AgoraBrasilia();

        await _reservaRepository.AtualizarAsync(reserva);
        return MapToResponse(reserva);
    }

    public async Task<ReservaResponseDto?> CheckoutAsync(int id, CheckoutDto dto)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        if (reserva.Status != StatusReserva.CheckinRealizado)
            throw new InvalidOperationException("Check-in não foi realizado");

        var formaPagamento = ParseFormaPagamento(dto.FormaPagamento);
        var saida = DateTimeHelper.AgoraBrasilia();
        var calculo = await CalcularCheckoutAsync(reserva, formaPagamento, dto.ComTraslado, saida);

        reserva.ValorDiaria = calculo.ValorDiaria;
        reserva.QtdDias = calculo.Previa.DiariasCompletas;
        reserva.ValorTotal = calculo.Previa.ValorTotal;
        reserva.DescontoAplicado = calculo.Previa.Desconto;
        reserva.ComTraslado = calculo.Previa.ComTraslado;
        reserva.ValorTraslado = calculo.Previa.ValorTraslado;
        reserva.ValorFinal = calculo.Previa.ValorFinal;
        reserva.FormaPagamento = formaPagamento;
        reserva.Pago = true;
        reserva.DataPagamento = saida;
        reserva.Status = StatusReserva.CheckoutRealizado;
        reserva.DataCheckout = saida;

        await _reservaRepository.AtualizarAsync(reserva);
        return MapToResponse(reserva);
    }

    public async Task<ReservaResponseDto?> CancelarAsync(int id)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        if (reserva.Status == StatusReserva.CheckoutRealizado)
            throw new InvalidOperationException("Não é possível cancelar uma reserva já finalizada");

        reserva.Status = StatusReserva.Cancelada;
        await _reservaRepository.AtualizarAsync(reserva);
        return MapToResponse(reserva);
    }

    public async Task<CupomEntradaDto?> GerarCupomEntradaAsync(int id)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        var config = await _configuracaoRepository.ObterAsync();

        return new CupomEntradaDto
        {
            NomeEstacionamento = config?.NomeEstacionamento ?? "Estacionamento",
            Endereco = config?.Endereco,
            Contato = config?.Contato,
            Cnpj = config?.Cnpj,
            Numero = reserva.Id,
            PlacaVeiculo = reserva.PlacaVeiculo ?? "-",
            DataHoraEntrada = reserva.DataCheckin ?? reserva.DataEntrada,
            TipoVaga = reserva.TipoVaga.ToString(),
            QtdDias = reserva.QtdDias,
            DataSaidaPrevista = reserva.DataSaidaPrevista,
            ValorDiaria = reserva.ValorDiaria,
            ValorTotal = reserva.ValorTotal
        };
    }

    public async Task<CupomSaidaDto?> GerarCupomSaidaAsync(int id)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null || reserva.Status != StatusReserva.CheckoutRealizado) return null;

        var config = await _configuracaoRepository.ObterAsync();

        var entrada = reserva.DataCheckin ?? reserva.DataEntrada;
        var saida = reserva.DataCheckout ?? DateTimeHelper.AgoraBrasilia();

        var preco = await _precoRepository.ObterAtivoAsync(reserva.TipoVaga);
        var adicionais = preco == null ? 0m : CalculadoraEstadia.Calcular(
            entrada, saida, preco.ValorHorasAdicionaisAte6h, preco.ValorHorasAdicionaisAte12h, preco.ValorDiaria).ValorHorasAdicionais;

        return new CupomSaidaDto
        {
            NomeEstacionamento = config?.NomeEstacionamento ?? "Estacionamento",
            Endereco = config?.Endereco,
            Contato = config?.Contato,
            Cnpj = config?.Cnpj,
            Numero = reserva.Id,
            PlacaVeiculo = reserva.PlacaVeiculo ?? "-",
            DataHoraEntrada = entrada,
            DataSaidaPrevista = reserva.DataSaidaPrevista,
            DataHoraSaida = saida,
            TipoVaga = reserva.TipoVaga.ToString(),
            QtdDias = reserva.QtdDias,
            Permanencia = CalculadoraEstadia.FormatarPermanencia(saida - entrada),
            ValorDiaria = reserva.ValorDiaria,
            ValorTotal = reserva.ValorTotal,
            DescontoAplicado = reserva.DescontoAplicado,
            ValorHorasAdicionais = adicionais,
            ComTraslado = reserva.ComTraslado,
            ValorTraslado = reserva.ValorTraslado,
            ValorFinal = reserva.ValorFinal,
            FormaPagamento = reserva.FormaPagamento?.ToString() ?? "-"
        };
    }


    public async Task<PreviaCheckoutDto?> PreviaCheckoutAsync(int id, string formaPagamento, bool comTraslado)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        if (reserva.Status != StatusReserva.CheckinRealizado)
            throw new InvalidOperationException("Só é possível calcular o check-out de uma reserva com check-in realizado");

        var forma = ParseFormaPagamento(formaPagamento);
        var calculo = await CalcularCheckoutAsync(reserva, forma, comTraslado, DateTimeHelper.AgoraBrasilia());
        return calculo.Previa;
    }

    public async Task<ReservaResponseDto?> AlterarFormaPagamentoAsync(int id, AlterarFormaPagamentoDto dto)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        if (reserva.Status != StatusReserva.CheckoutRealizado)
            throw new InvalidOperationException("A forma de pagamento só pode ser corrigida depois do check-out");

        var forma = ParseFormaPagamento(dto.FormaPagamento);
        var config = await _configuracaoRepository.ObterAsync();

        var entrada = reserva.DataCheckin ?? reserva.DataEntrada;
        var saida = reserva.DataCheckout ?? DateTimeHelper.AgoraBrasilia();

        // Mantém o valor da estadia já cobrado (sem traslado); só o desconto e o traslado são refeitos.
        var valorEstadia = reserva.ValorTotal - reserva.ValorTraslado;

        // Quantidade de diárias que dão direito ao desconto depende só do tempo de permanência.
        var diariasParaDesconto = CalculadoraEstadia.Calcular(entrada, saida, 0m, 0m, 0m).DiariasParaDesconto;

        decimal desconto = 0m;
        if (forma == FormaPagamento.Pix || forma == FormaPagamento.Dinheiro)
        {
            var descontoPorDiaria = await ObterDescontoPorDiariaAsync(reserva, diariasParaDesconto);
            desconto = descontoPorDiaria * diariasParaDesconto;
        }

        var comTraslado = dto.ComTraslado ?? reserva.ComTraslado;
        var valorTraslado = reserva.ValorTraslado;
        if (dto.ComTraslado.HasValue && dto.ComTraslado.Value != reserva.ComTraslado)
            valorTraslado = CalcularTraslado(comTraslado, saida - entrada, config);

        reserva.FormaPagamento = forma;
        reserva.DescontoAplicado = desconto;
        reserva.ComTraslado = comTraslado;
        reserva.ValorTraslado = comTraslado ? valorTraslado : 0m;
        reserva.ValorTotal = valorEstadia + reserva.ValorTraslado;
        reserva.ValorFinal = valorEstadia - desconto + reserva.ValorTraslado;

        await _reservaRepository.AtualizarAsync(reserva);
        return MapToResponse(reserva);
    }

    public async Task<ReservaResponseDto?> AtualizarDadosVeiculoAsync(int id, AtualizarDadosVeiculoDto dto)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        reserva.MarcaVeiculo = NormalizarTexto(dto.MarcaVeiculo);
        reserva.ModeloVeiculo = NormalizarTexto(dto.ModeloVeiculo);
        reserva.CorVeiculo = NormalizarTexto(dto.CorVeiculo);

        await _reservaRepository.AtualizarAsync(reserva);
        return MapToResponse(reserva);
    }

    public async Task<ConflitoPlacaDto?> VerificarConflitoAsync(string placa, DateTime dataEntrada, DateTime dataSaidaPrevista)
    {
        if (string.IsNullOrWhiteSpace(placa)) return null;

        var existente = await _reservaRepository.ObterConflitoPorPlacaAsync(placa, dataEntrada, dataSaidaPrevista);
        if (existente == null) return null;

        return new ConflitoPlacaDto
        {
            Id = existente.Id,
            PlacaVeiculo = existente.PlacaVeiculo ?? string.Empty,
            DataEntrada = existente.DataEntrada,
            DataSaidaPrevista = existente.DataSaidaPrevista,
            Status = existente.Status.ToString(),
            TipoVaga = existente.TipoVaga.ToString(),
            // Reserva que já deu entrada no pátio não é sobrescrita.
            PodeAtualizar = PodeAlterarPeriodo(existente)
        };
    }

    public async Task<ReservaResponseDto?> AlterarAdminAsync(int id, AlterarReservaAdminDto dto)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        if (!PodeAlterarPeriodo(reserva))
            throw new InvalidOperationException("Esta reserva não pode mais ser alterada no status atual");

        var entrada = dto.DataEntrada ?? reserva.DataEntrada;
        var tipoVaga = string.IsNullOrWhiteSpace(dto.TipoVaga)
            ? reserva.TipoVaga
            : ParseTipoVaga(dto.TipoVaga);

        await ReaplicarPeriodoAsync(reserva, entrada, dto.DataSaidaPrevista, tipoVaga, admin: true);
        return MapToResponse(reserva);
    }

    public async Task<ReservaResponseDto?> AlterarClienteAsync(int id, AlterarReservaClienteDto dto)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        // O cliente se identifica com placa + telefone (sem login).
        var placaConfere = string.Equals(
            PlacaHelper.Normalizar(reserva.PlacaVeiculo), PlacaHelper.Normalizar(dto.PlacaVeiculo), StringComparison.Ordinal);
        var telefoneConfere = ApenasDigitos(reserva.TelefoneCliente) == ApenasDigitos(dto.TelefoneCliente)
            && ApenasDigitos(dto.TelefoneCliente).Length > 0;

        if (!placaConfere || !telefoneConfere)
            throw new InvalidOperationException("Não foi possível confirmar seus dados. Confira a placa e o telefone.");

        if (!PodeAlterarPeriodo(reserva) || reserva.Status == StatusReserva.CheckinRealizado)
            throw new InvalidOperationException("Esta reserva não pode mais ser alterada");

        var entrada = dto.DataEntrada ?? reserva.DataEntrada;
        var tipoVaga = string.IsNullOrWhiteSpace(dto.TipoVaga)
            ? reserva.TipoVaga
            : ParseTipoVaga(dto.TipoVaga);

        var periodoMudou = entrada != reserva.DataEntrada || dto.DataSaidaPrevista != reserva.DataSaidaPrevista;
        if (periodoMudou)
            await VerificarBloqueioAsync(entrada, dto.DataSaidaPrevista, tipoVaga);

        await ReaplicarPeriodoAsync(reserva, entrada, dto.DataSaidaPrevista, tipoVaga);
        return MapToResponse(reserva);
    }

    /// <summary>
    /// Edição completa pelo admin. Dados do cliente/veículo/observações valem em qualquer status (menos cancelada);
    /// período só enquanto Pendente/Confirmada; tipo de vaga também após o check-in (o check-out cobra pela vaga atual).
    /// </summary>
    public async Task<ReservaResponseDto?> EditarAdminAsync(int id, EditarReservaAdminDto dto)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        if (reserva.Status == StatusReserva.Cancelada)
            throw new InvalidOperationException("Reserva cancelada não pode ser editada");

        var nome = NormalizarTexto(dto.NomeCliente)
            ?? throw new InvalidOperationException("O nome é obrigatório");
        var telefone = NormalizarTexto(dto.TelefoneCliente)
            ?? throw new InvalidOperationException("O telefone é obrigatório");
        var placa = NormalizarTexto(PlacaHelper.Normalizar(dto.PlacaVeiculo));

        var tipoVaga = string.IsNullOrWhiteSpace(dto.TipoVaga) ? reserva.TipoVaga : ParseTipoVaga(dto.TipoVaga);
        var entrada = dto.DataEntrada ?? reserva.DataEntrada;
        var saida = dto.DataSaidaPrevista ?? reserva.DataSaidaPrevista;

        var mudouVaga = tipoVaga != reserva.TipoVaga;
        var mudouPeriodo = entrada != reserva.DataEntrada || saida != reserva.DataSaidaPrevista;

        if (mudouPeriodo && !PodeAlterarPeriodo(reserva))
            throw new InvalidOperationException("O período só pode ser alterado enquanto a reserva está Pendente ou Confirmada");

        if (mudouVaga && reserva.Status == StatusReserva.CheckoutRealizado)
            throw new InvalidOperationException("O tipo de vaga não pode ser alterado depois do check-out");

        var estaNoPatio = reserva.Status is StatusReserva.CheckinRealizado or StatusReserva.CheckoutRealizado;
        if (estaNoPatio && placa == null)
            throw new InvalidOperationException("A placa é obrigatória em reservas com check-in");

        // Mesma placa não pode estar em duas reservas ativas que se cruzam
        var placaMudou = !string.Equals(placa, reserva.PlacaVeiculo, StringComparison.OrdinalIgnoreCase);
        if (placa != null && reserva.Status != StatusReserva.CheckoutRealizado && (placaMudou || mudouPeriodo))
        {
            var conflito = await _reservaRepository.ObterConflitoPorPlacaAsync(placa, entrada, saida, reserva.Id);
            if (conflito != null)
                throw new InvalidOperationException(
                    $"Já existe a reserva #{conflito.Id} para a placa {placa} em um período que se cruza com este");
        }

        void AplicarCampos(Reserva r)
        {
            r.NomeCliente = nome;
            r.TelefoneCliente = telefone;
            r.CpfCliente = NormalizarTexto(dto.CpfCliente);
            r.PlacaVeiculo = placa;
            r.MarcaVeiculo = NormalizarTexto(dto.MarcaVeiculo);
            r.ModeloVeiculo = NormalizarTexto(dto.ModeloVeiculo);
            r.CorVeiculo = NormalizarTexto(dto.CorVeiculo);
            if (dto.QtdPessoas.HasValue) r.QtdPessoas = dto.QtdPessoas.Value;
            r.Observacoes = NormalizarTexto(dto.Observacoes);
        }

        if (mudouPeriodo || mudouVaga)
        {
            // Refaz disponibilidade e valores previstos; os campos só são aplicados se tudo for válido
            await ReaplicarPeriodoAsync(
                reserva, entrada, saida, tipoVaga, AplicarCampos, admin: true, permitirExcedente: dto.PermitirExcedente);
        }
        else
        {
            AplicarCampos(reserva);
            await _reservaRepository.AtualizarAsync(reserva);
        }

        return MapToResponse(reserva);
    }

    /// <summary>Lista as reservas futuras e ainda não iniciadas da placa, desde que o telefone confira.</summary>
    public async Task<IReadOnlyList<ReservaClienteResumoDto>> ConsultarClienteAsync(ConsultaReservaClienteDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.PlacaVeiculo) || ApenasDigitos(dto.TelefoneCliente).Length == 0)
            return Array.Empty<ReservaClienteResumoDto>();

        var agora = DateTimeHelper.AgoraBrasilia();
        var config = await _configuracaoRepository.ObterAsync();
        var horasLimite = RegraAlteracaoCliente.HorasLimite(config?.HorasAntecedenciaConfirmacao ?? 0);

        var reservas = await _reservaRepository.ObterAtivasFuturasPorPlacaAsync(dto.PlacaVeiculo, agora);

        // Sem telefone conferindo, nada volta: a placa sozinha não identifica o dono da reserva.
        return reservas
            .Where(r => TelefoneConfere(r.TelefoneCliente, dto.TelefoneCliente))
            .Select(r => MapToResumoCliente(r, agora, horasLimite))
            .ToList();
    }

    /// <summary>Cliente altera marca/modelo/cor e tipo de vaga da própria reserva, até o limite de antecedência.</summary>
    public async Task<ReservaResponseDto?> AlterarDadosClienteAsync(int id, AlterarDadosClienteDto dto)
    {
        var reserva = await _reservaRepository.ObterPorIdAsync(id);
        if (reserva == null) return null;

        var placaConfere = string.Equals(
            PlacaHelper.Normalizar(reserva.PlacaVeiculo), PlacaHelper.Normalizar(dto.PlacaVeiculo), StringComparison.Ordinal);

        if (!placaConfere || !TelefoneConfere(reserva.TelefoneCliente, dto.TelefoneCliente))
            throw new InvalidOperationException("Não foi possível confirmar seus dados. Confira a placa e o telefone.");

        if (!PodeAlterarPeriodo(reserva))
            throw new InvalidOperationException("Esta reserva não pode mais ser alterada");

        var config = await _configuracaoRepository.ObterAsync();
        var horasLimite = RegraAlteracaoCliente.HorasLimite(config?.HorasAntecedenciaConfirmacao ?? 0);

        if (!RegraAlteracaoCliente.PodeAlterar(
                DateTimeHelper.AgoraBrasilia(), reserva.DataEntrada, horasLimite, reserva.MensagemConfirmacaoEnviada))
            throw new InvalidOperationException(RegraAlteracaoCliente.MensagemBloqueio(horasLimite));

        var tipoVaga = string.IsNullOrWhiteSpace(dto.TipoVaga) ? reserva.TipoVaga : ParseTipoVaga(dto.TipoVaga);

        void AplicarCampos(Reserva r)
        {
            r.MarcaVeiculo = NormalizarTexto(dto.MarcaVeiculo);
            r.ModeloVeiculo = NormalizarTexto(dto.ModeloVeiculo);
            r.CorVeiculo = NormalizarTexto(dto.CorVeiculo);
        }

        if (tipoVaga != reserva.TipoVaga)
        {
            // Trocar para um tipo de vaga bloqueado no período não é permitido (bloqueios de todas as vagas não barram a troca)
            await VerificarBloqueioAsync(reserva.DataEntrada, reserva.DataSaidaPrevista, tipoVaga, apenasDoTipo: true);

            // Trocar a vaga exige vaga livre do novo tipo e refaz o valor previsto
            await ReaplicarPeriodoAsync(reserva, reserva.DataEntrada, reserva.DataSaidaPrevista, tipoVaga, AplicarCampos);
        }
        else
        {
            AplicarCampos(reserva);
            await _reservaRepository.AtualizarAsync(reserva);
        }

        return MapToResponse(reserva);
    }

    // ---------- Regras internas ----------

    private sealed record CalculoCheckout(PreviaCheckoutDto Previa, decimal ValorDiaria);

    /// <summary>
    /// Calcula o check-out pelo tempo real de permanência. Usado pela prévia e pelo check-out de verdade,
    /// para que os dois sempre mostrem exatamente o mesmo valor.
    /// </summary>
    private async Task<CalculoCheckout> CalcularCheckoutAsync(
        Reserva reserva, FormaPagamento forma, bool comTraslado, DateTime saida)
    {
        var preco = await _precoRepository.ObterAtivoAsync(reserva.TipoVaga)
            ?? throw new InvalidOperationException($"Nenhum preço ativo para vaga {reserva.TipoVaga}");
        var config = await _configuracaoRepository.ObterAsync();

        var entrada = reserva.DataCheckin ?? reserva.DataEntrada;

        // Cobrança pelo tempo REAL: cada 24h = 1 diária; o resto entra em faixa (até 6h, até 12h, 12h ou mais = diária cheia)
        var estadia = CalculadoraEstadia.Calcular(
            entrada, saida, preco.ValorHorasAdicionaisAte6h, preco.ValorHorasAdicionaisAte12h, preco.ValorDiaria);

        // Desconto Pix/Dinheiro por diária cheia cobrada (inclui o parcial a partir de 12h)
        decimal desconto = 0m;
        if (forma == FormaPagamento.Pix || forma == FormaPagamento.Dinheiro)
            desconto = preco.DescontoPixDinheiro * estadia.DiariasParaDesconto;

        var gratis = comTraslado && TrasladoGratis(estadia.Permanencia, config);
        var valorTraslado = CalcularTraslado(comTraslado, estadia.Permanencia, config);

        var previa = new PreviaCheckoutDto
        {
            DataEntrada = entrada,
            DataSaida = saida,
            Permanencia = CalculadoraEstadia.FormatarPermanencia(estadia.Permanencia),
            FormaPagamento = forma.ToString(),
            DiariasCompletas = estadia.DiariasCompletas,
            DiariasCobradas = estadia.DiariasParaDesconto,
            ValorEstadia = estadia.ValorEstadia,
            ValorHorasAdicionais = estadia.ValorHorasAdicionais,
            DescontoPixDinheiroPorDia = preco.DescontoPixDinheiro,
            Desconto = desconto,
            ComTraslado = comTraslado,
            TrasladoGratis = gratis,
            ValorTraslado = valorTraslado,
            ValorTotal = estadia.ValorEstadia + valorTraslado,
            ValorFinal = estadia.ValorEstadia - desconto + valorTraslado
        };

        return new CalculoCheckout(previa, preco.ValorDiaria);
    }

    /// <summary>Traslado é grátis a partir de N diárias de 24h, ou seja, N x 24 horas de permanência (padrão: 48h).</summary>
    private static bool TrasladoGratis(TimeSpan permanencia, ConfiguracaoEstacionamento? config)
    {
        var diasGratis = config?.TrasladoGratisAPartirDiarias ?? 2;
        return permanencia >= TimeSpan.FromHours(diasGratis * 24d);
    }

    private static decimal CalcularTraslado(bool comTraslado, TimeSpan permanencia, ConfiguracaoEstacionamento? config)
    {
        if (!comTraslado) return 0m;
        return TrasladoGratis(permanencia, config) ? 0m : (config?.ValorTraslado ?? 0m);
    }

    /// <summary>
    /// Desconto por diária a usar ao corrigir o pagamento: o que já foi aplicado antes (mantém o preço da época),
    /// ou o desconto do preço ativo quando antes não havia desconto.
    /// </summary>
    private async Task<decimal> ObterDescontoPorDiariaAsync(Reserva reserva, int diariasParaDesconto)
    {
        if (reserva.DescontoAplicado > 0m && diariasParaDesconto > 0)
            return reserva.DescontoAplicado / diariasParaDesconto;

        var preco = await _precoRepository.ObterAtivoAsync(reserva.TipoVaga);
        return preco?.DescontoPixDinheiro ?? 0m;
    }

    private async Task VerificarBloqueioAsync(
        DateTime inicio, DateTime fim, TipoVaga? tipoVaga = null, bool apenasDoTipo = false)
    {
        var bloqueio = await _bloqueioRepository.ObterQueCruzaAsync(inicio, fim, tipoVaga, apenasDoTipo);
        if (bloqueio != null)
            throw new InvalidOperationException(BloqueioMensagem.Montar(bloqueio));
    }

    private static bool PodeAlterarPeriodo(Reserva r) =>
        r.Status is StatusReserva.Pendente or StatusReserva.Confirmada;

    /// <summary>Aplica novo período/vaga a uma reserva ainda não iniciada, refazendo disponibilidade e valores.</summary>
    private async Task ReaplicarPeriodoAsync(
        Reserva reserva, DateTime entrada, DateTime saidaPrevista, TipoVaga tipoVaga,
        Action<Reserva>? aplicarAlteracoes = null, bool admin = false, bool permitirExcedente = false)
    {
        if (saidaPrevista <= entrada)
            throw new InvalidOperationException("A saída deve ser depois da entrada");

        var preco = await _precoRepository.ObterAtivoAsync(tipoVaga)
            ?? throw new InvalidOperationException($"Nenhum preço ativo para vaga {tipoVaga}");

        var estadia = CalculadoraEstadia.Calcular(
            entrada, saidaPrevista,
            preco.ValorHorasAdicionaisAte6h, preco.ValorHorasAdicionaisAte12h, preco.ValorDiaria);

        // A própria reserva não conta como vaga ocupada na verificação.
        // Reserva excedente editada pelo admin não é barrada pela lotação; a marca só se mantém se o dia ainda estiver lotado.
        // Com PermitirExcedente o admin confirma a troca num dia lotado e a reserva passa a ser excedente.
        // Edição feita pelo cliente nunca ignora a lotação.
        var faltaDeVaga = await ObterFaltaDeVagaAsync(tipoVaga, entrada, estadia.DiariasCobradas, reserva.Id);
        var excedenteMantido = admin && reserva.Excedente;
        if (faltaDeVaga != null && !excedenteMantido && !permitirExcedente)
            throw new SemVagasException(faltaDeVaga);
        if (excedenteMantido || permitirExcedente)
            reserva.Excedente = faltaDeVaga != null;

        reserva.DataEntrada = entrada;
        reserva.DataSaidaPrevista = saidaPrevista;
        reserva.TipoVaga = tipoVaga;
        reserva.QtdDias = estadia.DiariasCompletas;
        reserva.ValorDiaria = preco.ValorDiaria;
        reserva.ValorTotal = estadia.ValorEstadia;
        reserva.ValorFinal = estadia.ValorEstadia;

        // Demais campos editados juntos: só entram depois que as validações acima passaram
        aplicarAlteracoes?.Invoke(reserva);

        await _reservaRepository.AtualizarAsync(reserva);
    }

    private static FormaPagamento ParseFormaPagamento(string valor) =>
        Enum.TryParse<FormaPagamento>(valor, true, out var forma)
            ? forma
            : throw new InvalidOperationException("Forma de pagamento inválida");

    private static TipoVaga ParseTipoVaga(string valor) =>
        Enum.TryParse<TipoVaga>(valor, true, out var tipo)
            ? tipo
            : throw new InvalidOperationException("Tipo de vaga inválido");

    private static string? NormalizarTexto(string? valor)
    {
        var texto = valor?.Trim();
        return string.IsNullOrEmpty(texto) ? null : texto;
    }

    private static string ApenasDigitos(string? valor) =>
        new((valor ?? string.Empty).Where(char.IsDigit).ToArray());

    /// <summary>Compara telefones só pelos dígitos, ignorando o código do país (55) quando informado.</summary>
    private static bool TelefoneConfere(string? cadastrado, string? informado)
    {
        static string SemPais(string digitos) =>
            digitos.Length > 11 && digitos.StartsWith("55") ? digitos[2..] : digitos;

        var a = SemPais(ApenasDigitos(cadastrado));
        var b = SemPais(ApenasDigitos(informado));
        return a.Length > 0 && a == b;
    }

    private static ReservaClienteResumoDto MapToResumoCliente(Reserva r, DateTime agora, int horasLimite)
    {
        var pode = RegraAlteracaoCliente.PodeAlterar(agora, r.DataEntrada, horasLimite, r.MensagemConfirmacaoEnviada);
        return new ReservaClienteResumoDto
        {
            Id = r.Id,
            PlacaVeiculo = r.PlacaVeiculo ?? string.Empty,
            MarcaVeiculo = r.MarcaVeiculo,
            ModeloVeiculo = r.ModeloVeiculo,
            CorVeiculo = r.CorVeiculo,
            TipoVaga = r.TipoVaga.ToString(),
            DataEntrada = r.DataEntrada,
            DataSaidaPrevista = r.DataSaidaPrevista,
            ValorTotal = r.ValorTotal,
            Status = r.Status.ToString(),
            PodeAlterar = pode,
            LimiteAlteracao = RegraAlteracaoCliente.Limite(r.DataEntrada, horasLimite),
            MotivoBloqueio = pode ? null : RegraAlteracaoCliente.MensagemBloqueio(horasLimite)
        };
    }

    private async Task VerificarDisponibilidadeAsync(TipoVaga tipoVaga, DateTime dataEntrada, int qtdDias, int? ignorarReservaId = null)
    {
        var falta = await ObterFaltaDeVagaAsync(tipoVaga, dataEntrada, qtdDias, ignorarReservaId);
        if (falta != null)
            throw new SemVagasException(falta);
    }

    /// <summary>Mensagem do primeiro dia sem vaga no período, ou null quando há vaga em todos os dias.</summary>
    private async Task<string?> ObterFaltaDeVagaAsync(
        TipoVaga tipoVaga, DateTime dataEntrada, int qtdDias, int? ignorarReservaId = null,
        IReadOnlyDictionary<(TipoVaga, DateTime), int>? jaReservadasNoLote = null)
    {
        var config = await _configuracaoRepository.ObterAsync()
            ?? throw new InvalidOperationException("Configuração do estacionamento não encontrada. Execute o seed primeiro.");

        var totalVagas = tipoVaga == TipoVaga.Coberta
            ? config.TotalVagasCoberta
            : config.TotalVagasDescoberta;

        for (int i = 0; i < qtdDias; i++)
        {
            var data = dataEntrada.Date.AddDays(i);
            var ocupadas = await _reservaRepository.ContarVagasOcupadasAsync(tipoVaga, data, ignorarReservaId);
            if (jaReservadasNoLote != null && jaReservadasNoLote.TryGetValue((tipoVaga, data), out var noLote))
                ocupadas += noLote;

            if (ocupadas >= totalVagas)
                return $"Não há vagas {tipoVaga} disponíveis para {data:dd/MM/yyyy}";
        }

        return null;
    }

    /// <summary>
    /// Confere o lote inteiro sem gravar nada, contando também os veículos anteriores do mesmo lote
    /// (dois carros no mesmo dia disputam a mesma vaga restante).
    /// </summary>
    private async Task<List<string>> ObterFaltasDeVagaLotePresencialAsync(IReadOnlyList<CarroPresencialLoteDto> carros)
    {
        var faltas = new List<string>();
        var noLote = new Dictionary<(TipoVaga, DateTime), int>();

        for (int i = 0; i < carros.Count; i++)
        {
            var carro = carros[i];
            var tipoVaga = Enum.Parse<TipoVaga>(carro.TipoVaga, true);
            var preco = await _precoRepository.ObterAtivoAsync(tipoVaga)
                ?? throw new InvalidOperationException($"Nenhum preço ativo para vaga {carro.TipoVaga}");

            var estadia = CalculadoraEstadia.Calcular(
                carro.DataEntrada, carro.DataSaidaPrevista,
                preco.ValorHorasAdicionaisAte6h, preco.ValorHorasAdicionaisAte12h, preco.ValorDiaria);

            var falta = await ObterFaltaDeVagaAsync(tipoVaga, carro.DataEntrada, estadia.DiariasCobradas, null, noLote);
            if (falta != null)
                faltas.Add($"Veículo {i + 1}: {falta}.");

            for (int d = 0; d < estadia.DiariasCobradas; d++)
            {
                var chave = (tipoVaga, carro.DataEntrada.Date.AddDays(d));
                noLote[chave] = noLote.GetValueOrDefault(chave) + 1;
            }
        }

        return faltas;
    }

    private static ReservaResponseDto MapToResponse(Reserva r) => new()
    {
        Id = r.Id,
        NomeCliente = r.NomeCliente,
        TelefoneCliente = r.TelefoneCliente,
        CpfCliente = r.CpfCliente,
        PlacaVeiculo = r.PlacaVeiculo,
        MarcaVeiculo = r.MarcaVeiculo,
        ModeloVeiculo = r.ModeloVeiculo,
        CorVeiculo = r.CorVeiculo,
        QtdPessoas = r.QtdPessoas,
        TipoVaga = r.TipoVaga.ToString(),
        DataEntrada = r.DataEntrada,
        QtdDias = r.QtdDias,
        DataSaidaPrevista = r.DataSaidaPrevista,
        ValorDiaria = r.ValorDiaria,
        ValorTotal = r.ValorTotal,
        DescontoAplicado = r.DescontoAplicado,
        ValorFinal = r.ValorFinal,
        ComTraslado = r.ComTraslado,
        ValorTraslado = r.ValorTraslado,
        FormaPagamento = r.FormaPagamento?.ToString(),
        Pago = r.Pago,
        Status = r.Status.ToString(),
        Origem = r.Origem.ToString(),
        Excedente = r.Excedente,
        DataCheckin = r.DataCheckin,
        DataCheckout = r.DataCheckout,
        Observacoes = r.Observacoes,
        DataCriacao = r.DataCriacao,
        ConfirmadaPeloCliente = r.ConfirmadaPeloCliente,
        MensagemConfirmacaoEnviada = r.MensagemConfirmacaoEnviada,
        DataEnvioConfirmacao = r.DataEnvioConfirmacao
    };
}
