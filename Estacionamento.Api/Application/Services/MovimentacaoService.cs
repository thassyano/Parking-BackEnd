using ClosedXML.Excel;
using Estacionamento.Api.Application.DTOs;
using Estacionamento.Api.Domain.Entities;
using Estacionamento.Api.Infrastructure.Repositories;

namespace Estacionamento.Api.Application.Services;

public interface IMovimentacaoService
{
    Task<MovimentacaoResponseDto> ObterAsync(FiltroMovimentacaoDto filtro);
    Task<byte[]> ExportarExcelAsync(FiltroMovimentacaoDto filtro);
}

/// <summary>
/// Entradas e saídas previstas de um período (reservas canceladas ficam de fora).
/// Substitui a consulta manual em "Reservas" por DataSaidaPrevista entre duas datas.
/// </summary>
public class MovimentacaoService : IMovimentacaoService
{
    private readonly IReservaRepository _reservaRepository;

    public MovimentacaoService(IReservaRepository reservaRepository)
    {
        _reservaRepository = reservaRepository;
    }

    public async Task<MovimentacaoResponseDto> ObterAsync(FiltroMovimentacaoDto filtro)
    {
        var entradas = (await _reservaRepository.ObterEntradasPrevistasAsync(filtro.Inicio, filtro.Fim))
            .Select(MapToItem).ToList();
        var saidas = (await _reservaRepository.ObterSaidasPrevistasAsync(filtro.Inicio, filtro.Fim))
            .Select(MapToItem).ToList();

        return new MovimentacaoResponseDto
        {
            Inicio = filtro.Inicio,
            Fim = filtro.Fim,
            TotalEntradas = entradas.Count,
            TotalSaidas = saidas.Count,
            TotalPessoasEntradas = entradas.Sum(e => e.QtdPessoas),
            TotalPessoasSaidas = saidas.Sum(s => s.QtdPessoas),
            Entradas = entradas,
            Saidas = saidas
        };
    }

    public async Task<byte[]> ExportarExcelAsync(FiltroMovimentacaoDto filtro)
    {
        var movimentacao = await ObterAsync(filtro);

        using var workbook = new XLWorkbook();

        AdicionarPlanilha(workbook, "Entradas previstas", movimentacao, movimentacao.Entradas, "Entrada prevista", movimentacao.TotalPessoasEntradas);
        AdicionarPlanilha(workbook, "Saidas previstas", movimentacao, movimentacao.Saidas, "Saida prevista", movimentacao.TotalPessoasSaidas);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void AdicionarPlanilha(
        XLWorkbook workbook, string nome, MovimentacaoResponseDto mov,
        List<MovimentacaoItemDto> itens, string colunaHorario, int totalPessoas)
    {
        var ws = workbook.Worksheets.Add(nome);
        var saidas = colunaHorario == "Saida prevista";

        ws.Cell("A1").Value = nome;
        ws.Cell("A1").Style.Font.Bold = true;
        ws.Cell("A1").Style.Font.FontSize = 16;
        ws.Cell("A2").Value = "Periodo:";
        ws.Cell("B2").Value = $"{mov.Inicio:dd/MM/yyyy HH:mm} a {mov.Fim:dd/MM/yyyy HH:mm}";
        ws.Cell("A3").Value = "Total de reservas:";
        ws.Cell("B3").Value = itens.Count;
        ws.Cell("A4").Value = "Total de pessoas:";
        ws.Cell("B4").Value = totalPessoas;

        var row = 6;
        var headers = new[]
        {
            "ID", colunaHorario, saidas ? "Entrada" : "Saida prevista", "Cliente", "Telefone", "Placa",
            "Veiculo", "Cor", "Pessoas", "Tipo Vaga", "Status", "Observacoes"
        };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(row, i + 1).Value = headers[i];
            ws.Cell(row, i + 1).Style.Font.Bold = true;
            ws.Cell(row, i + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
        }
        row++;

        foreach (var i in itens)
        {
            var principal = saidas ? i.DataSaidaPrevista : i.DataEntrada;
            var secundaria = saidas ? i.DataEntrada : i.DataSaidaPrevista;
            var veiculo = string.Join(" ", new[] { i.MarcaVeiculo, i.ModeloVeiculo }.Where(v => !string.IsNullOrWhiteSpace(v)));

            ws.Cell(row, 1).Value = i.ReservaId;
            ws.Cell(row, 2).Value = principal.ToString("dd/MM/yyyy HH:mm");
            ws.Cell(row, 3).Value = secundaria.ToString("dd/MM/yyyy HH:mm");
            ws.Cell(row, 4).Value = i.NomeCliente;
            ws.Cell(row, 5).Value = i.TelefoneCliente;
            ws.Cell(row, 6).Value = i.PlacaVeiculo ?? "-";
            ws.Cell(row, 7).Value = string.IsNullOrEmpty(veiculo) ? "-" : veiculo;
            ws.Cell(row, 8).Value = i.CorVeiculo ?? "-";
            ws.Cell(row, 9).Value = i.QtdPessoas;
            ws.Cell(row, 10).Value = i.TipoVaga;
            ws.Cell(row, 11).Value = i.Status;
            ws.Cell(row, 12).Value = i.Observacoes ?? string.Empty;
            row++;
        }

        ws.Columns().AdjustToContents();
    }

    private static MovimentacaoItemDto MapToItem(Reserva r) => new()
    {
        ReservaId = r.Id,
        NomeCliente = r.NomeCliente,
        TelefoneCliente = r.TelefoneCliente,
        PlacaVeiculo = r.PlacaVeiculo,
        MarcaVeiculo = r.MarcaVeiculo,
        ModeloVeiculo = r.ModeloVeiculo,
        CorVeiculo = r.CorVeiculo,
        QtdPessoas = r.QtdPessoas,
        TipoVaga = r.TipoVaga.ToString(),
        DataEntrada = r.DataEntrada,
        DataSaidaPrevista = r.DataSaidaPrevista,
        Status = r.Status.ToString(),
        Observacoes = r.Observacoes
    };
}
