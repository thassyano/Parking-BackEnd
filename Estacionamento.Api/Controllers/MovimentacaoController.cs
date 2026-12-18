using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Estacionamento.Api.Application.DTOs;
using Estacionamento.Api.Application.Services;

namespace Estacionamento.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MovimentacaoController : ControllerBase
{
    private readonly IMovimentacaoService _movimentacaoService;

    public MovimentacaoController(IMovimentacaoService movimentacaoService)
    {
        _movimentacaoService = movimentacaoService;
    }

    /// <summary>Entradas e saídas previstas entre dois momentos (data e hora), ex.: ?inicio=2026-11-19T22:30:00&amp;fim=2026-11-22T23:59:59</summary>
    [HttpGet]
    public async Task<IActionResult> Obter([FromQuery] FiltroMovimentacaoDto filtro)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (filtro.Fim < filtro.Inicio)
            return BadRequest(new { message = "O fim deve ser maior ou igual ao início" });

        var resultado = await _movimentacaoService.ObterAsync(filtro);
        return Ok(resultado);
    }

    /// <summary>Mesmo conteúdo da consulta, em planilha Excel (uma aba de entradas e outra de saídas).</summary>
    [HttpGet("exportar-excel")]
    public async Task<IActionResult> ExportarExcel([FromQuery] FiltroMovimentacaoDto filtro)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (filtro.Fim < filtro.Inicio)
            return BadRequest(new { message = "O fim deve ser maior ou igual ao início" });

        var arquivo = await _movimentacaoService.ExportarExcelAsync(filtro);

        var nomeArquivo = $"movimentacao-{filtro.Inicio:yyyy-MM-dd_HH-mm}-a-{filtro.Fim:yyyy-MM-dd_HH-mm}.xlsx";
        return File(arquivo, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nomeArquivo);
    }
}
