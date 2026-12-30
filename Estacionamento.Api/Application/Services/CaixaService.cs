using ClosedXML.Excel;
using Estacionamento.Api.Application.DTOs;
using Estacionamento.Api.Domain.Entities;
using Estacionamento.Api.Infrastructure.Repositories;

namespace Estacionamento.Api.Application.Services;

public interface ICaixaService
{
    Task<FechamentoCaixaResponseDto> GerarFechamentoAsync(FiltroFechamentoCaixaDto filtro);
    Task<byte[]> ExportarExcelAsync(FiltroFechamentoCaixaDto filtro);
}

public class CaixaService : ICaixaService
{
    private readonly IReservaRepository _reservaRepository;

    public CaixaService(IReservaRepository reservaRepository)
    {
        _reservaRepository = reservaRepository;
    }

    public async Task<FechamentoCaixaResponseDto> GerarFechamentoAsync(FiltroFechamentoCaixaDto filtro)
    {
        var movimento = (await _reservaRepository.ObterMovimentoCaixaAsync(filtro.DataInicio, filtro.DataFim)).ToList();
        bool NoPeriodo(DateTime? data) => data >= filtro.DataInicio && data <= filtro.DataFim;

        var previstas = movimento.Where(r => NoPeriodo(r.DataEntrada)).ToList();
        var entradas = movimento.Where(r => NoPeriodo(r.DataEntrada) || NoPeriodo(r.DataCheckin)).ToList();
        // O caixa é pela data do pagamento (check-out), não pela data de entrada do veículo.
        var pagas = movimento.Where(r => r.Pago && NoPeriodo(r.DataPagamento)).OrderBy(r => r.DataPagamento).ToList();

        return new FechamentoCaixaResponseDto
        {
            DataInicio = filtro.DataInicio,
            DataFim = filtro.DataFim,
            TotalReservas = previstas.Count,
            CheckinsRealizados = movimento.Count(r => r.Status != StatusReserva.Cancelada && NoPeriodo(r.DataCheckin)),
            ReservasPagas = pagas.Count,
            ReservasCanceladas = previstas.Count(r => r.Status == StatusReserva.Cancelada),
            ReservasPendentes = previstas.Count(r => !r.Pago && r.Status != StatusReserva.Cancelada),
            ReceitaTotal = pagas.Sum(r => r.ValorFinal),
            ReceitaPix = pagas.Where(r => r.FormaPagamento == FormaPagamento.Pix).Sum(r => r.ValorFinal),
            ReceitaCartao = pagas.Where(r => r.FormaPagamento == FormaPagamento.Cartao).Sum(r => r.ValorFinal),
            ReceitaDinheiro = pagas.Where(r => r.FormaPagamento == FormaPagamento.Dinheiro).Sum(r => r.ValorFinal),
            VagasCobertas = pagas.Count(r => r.TipoVaga == TipoVaga.Coberta),
            VagasDescobertas = pagas.Count(r => r.TipoVaga == TipoVaga.Descoberta),
            Reservas = entradas.Select(ParaResumo).ToList(),
            Saidas = pagas.Select(ParaResumo).ToList()
        };
    }

    private static ReservaResumoCaixaDto ParaResumo(Reserva r) => new()
    {
        ReservaId = r.Id,
        NomeCliente = r.NomeCliente,
        TelefoneCliente = r.TelefoneCliente,
        PlacaVeiculo = r.PlacaVeiculo,
        TipoVaga = r.TipoVaga.ToString(),
        DataEntrada = r.DataEntrada,
        DataCheckin = r.DataCheckin,
        DataPagamento = r.DataPagamento,
        QtdDias = r.QtdDias,
        ValorFinal = r.ValorFinal,
        FormaPagamento = r.FormaPagamento?.ToString(),
        Status = r.Status.ToString(),
        Pago = r.Pago
    };

    public async Task<byte[]> ExportarExcelAsync(FiltroFechamentoCaixaDto filtro)
    {
        var fechamento = await GerarFechamentoAsync(filtro);

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Fechamento de Caixa");

        ws.Cell("A1").Value = "Fechamento de Caixa";
        ws.Cell("A1").Style.Font.Bold = true;
        ws.Cell("A1").Style.Font.FontSize = 16;
        ws.Cell("A3").Value = "Periodo:";
        ws.Cell("B3").Value = $"{fechamento.DataInicio:dd/MM/yyyy HH:mm} a {fechamento.DataFim:dd/MM/yyyy HH:mm}";

        ws.Cell("A5").Value = "Resumo";
        ws.Cell("A5").Style.Font.Bold = true;
        ws.Cell("A6").Value = "Total de Reservas:";  ws.Cell("B6").Value = fechamento.TotalReservas;
        ws.Cell("A7").Value = "Check-outs pagos:";   ws.Cell("B7").Value = fechamento.ReservasPagas;
        ws.Cell("A8").Value = "Canceladas:";         ws.Cell("B8").Value = fechamento.ReservasCanceladas;
        ws.Cell("A9").Value = "Pendentes:";          ws.Cell("B9").Value = fechamento.ReservasPendentes;
        ws.Cell("A10").Value = "Check-ins:";         ws.Cell("B10").Value = fechamento.CheckinsRealizados;

        ws.Cell("A11").Value = "Receita por Forma de Pagamento";
        ws.Cell("A11").Style.Font.Bold = true;
        ws.Cell("A12").Value = "Pix:";       ws.Cell("B12").Value = fechamento.ReceitaPix;       ws.Cell("B12").Style.NumberFormat.Format = "R$ #,##0.00";
        ws.Cell("A13").Value = "Cartao:";    ws.Cell("B13").Value = fechamento.ReceitaCartao;    ws.Cell("B13").Style.NumberFormat.Format = "R$ #,##0.00";
        ws.Cell("A14").Value = "Dinheiro:";  ws.Cell("B14").Value = fechamento.ReceitaDinheiro;  ws.Cell("B14").Style.NumberFormat.Format = "R$ #,##0.00";
        ws.Cell("A15").Value = "TOTAL:";     ws.Cell("B15").Value = fechamento.ReceitaTotal;     ws.Cell("B15").Style.NumberFormat.Format = "R$ #,##0.00";
        ws.Cell("A15").Style.Font.Bold = true;
        ws.Cell("B15").Style.Font.Bold = true;

        var row = EscreverTabela(ws, 17, "Check-outs e pagamentos do periodo", fechamento.Saidas);
        EscreverTabela(ws, row + 1, "Entradas do periodo", fechamento.Reservas);

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static int EscreverTabela(IXLWorksheet ws, int row, string titulo, List<ReservaResumoCaixaDto> reservas)
    {
        ws.Cell(row, 1).Value = titulo;
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        var headers = new[] { "ID", "Cliente", "Telefone", "Placa", "Tipo Vaga", "Entrada", "Check-in", "Pago em", "Dias", "Valor", "Pagamento", "Status", "Pago" };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(row, i + 1).Value = headers[i];
            ws.Cell(row, i + 1).Style.Font.Bold = true;
            ws.Cell(row, i + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
        }
        row++;

        foreach (var r in reservas)
        {
            ws.Cell(row, 1).Value = r.ReservaId;
            ws.Cell(row, 2).Value = r.NomeCliente;
            ws.Cell(row, 3).Value = r.TelefoneCliente;
            ws.Cell(row, 4).Value = r.PlacaVeiculo ?? "-";
            ws.Cell(row, 5).Value = r.TipoVaga;
            ws.Cell(row, 6).Value = r.DataEntrada.ToString("dd/MM/yyyy HH:mm");
            ws.Cell(row, 7).Value = r.DataCheckin?.ToString("dd/MM/yyyy HH:mm") ?? "-";
            ws.Cell(row, 8).Value = r.DataPagamento?.ToString("dd/MM/yyyy HH:mm") ?? "-";
            ws.Cell(row, 9).Value = r.QtdDias;
            ws.Cell(row, 10).Value = r.ValorFinal;
            ws.Cell(row, 10).Style.NumberFormat.Format = "R$ #,##0.00";
            ws.Cell(row, 11).Value = r.FormaPagamento ?? "-";
            ws.Cell(row, 12).Value = r.Status;
            ws.Cell(row, 13).Value = r.Pago ? "Sim" : "Nao";
            row++;
        }

        return row;
    }
}
