using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Estacionamento.Api.Application.DTOs;
using Estacionamento.Api.Application.Services;
using Estacionamento.Api.Domain.Entities;
using Estacionamento.Api.Helpers;
using Estacionamento.Api.Infrastructure.Repositories;

namespace Estacionamento.Api.Controllers;

/// <summary>
/// Bloqueio de novas reservas ONLINE em um período. Reservas presenciais continuam permitidas.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class BloqueiosController : ControllerBase
{
    private readonly IBloqueioReservaRepository _repository;
    private readonly ILogAtividadeService _logService;

    public BloqueiosController(IBloqueioReservaRepository repository, ILogAtividadeService logService)
    {
        _repository = repository;
        _logService = logService;
    }

    /// <summary>Lista os bloqueios ativos que ainda não terminaram</summary>
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Listar()
    {
        var bloqueios = await _repository.ObterAtivosAsync();
        return Ok(bloqueios.Select(MapToResponse));
    }

    /// <summary>Público: informa se o período escolhido cai em um bloqueio (usado na tela do cliente)</summary>
    [HttpGet("verificar")]
    public async Task<IActionResult> Verificar([FromQuery] DateTime inicio, [FromQuery] DateTime fim)
    {
        if (fim <= inicio)
            return Ok(new BloqueioStatusDto { Bloqueado = false });

        var cruzam = await _repository.ObterTodosQueCruzamAsync(inicio, fim);
        if (cruzam.Count == 0)
            return Ok(new BloqueioStatusDto { Bloqueado = false });

        // Bloqueio sem tipo vale para as duas vagas; os demais valem só para o seu tipo
        var paraTodas = cruzam.FirstOrDefault(b => b.TipoVaga == null);
        var daCoberta = paraTodas ?? cruzam.FirstOrDefault(b => b.TipoVaga == TipoVaga.Coberta);
        var daDescoberta = paraTodas ?? cruzam.FirstOrDefault(b => b.TipoVaga == TipoVaga.Descoberta);

        var tiposBloqueados = new List<string>();
        if (daCoberta != null) tiposBloqueados.Add(nameof(TipoVaga.Coberta));
        if (daDescoberta != null) tiposBloqueados.Add(nameof(TipoVaga.Descoberta));

        if (tiposBloqueados.Count == 0)
            return Ok(new BloqueioStatusDto { Bloqueado = false });

        var tudoBloqueado = daCoberta != null && daDescoberta != null;
        var principal = paraTodas ?? daCoberta ?? daDescoberta!;

        return Ok(new BloqueioStatusDto
        {
            Bloqueado = tudoBloqueado,
            TiposBloqueados = tiposBloqueados,
            // Com os dois tipos bloqueados por bloqueios separados, a mensagem não cita um tipo só
            Mensagem = BloqueioMensagem.Montar(principal, mencionarTipo: !tudoBloqueado),
            DataInicio = principal.DataInicio,
            DataFim = principal.DataFim
        });
    }

    /// <summary>Cria um bloqueio de reservas online</summary>
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Criar([FromBody] CriarBloqueioReservaDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (dto.DataFim <= dto.DataInicio)
            return BadRequest(new { message = "A data final deve ser depois da data inicial" });

        // Vazio = todas as vagas; senão precisa ser um tipo existente
        TipoVaga? tipoVaga = null;
        if (!string.IsNullOrWhiteSpace(dto.TipoVaga))
        {
            if (!Enum.TryParse<TipoVaga>(dto.TipoVaga, true, out var tipo) || !Enum.IsDefined(tipo))
                return BadRequest(new { message = "Tipo de vaga inválido" });
            tipoVaga = tipo;
        }

        var bloqueio = await _repository.CriarAsync(new BloqueioReserva
        {
            DataInicio = dto.DataInicio,
            DataFim = dto.DataFim,
            Motivo = string.IsNullOrWhiteSpace(dto.Motivo) ? null : dto.Motivo.Trim(),
            TipoVaga = tipoVaga,
            CriadoPor = User.FindFirst(ClaimTypes.Name)?.Value
        });

        await _logService.RegistrarAsync(LogAtividadeHttpExtensions.CriarRegistro(
            User, AcaoLog.BloqueioCriado,
            $"Reservas online {DescreverAlvo(bloqueio)} bloqueadas de {bloqueio.DataInicio:dd/MM/yyyy HH:mm} até {bloqueio.DataFim:dd/MM/yyyy HH:mm}",
            "BloqueioReserva", bloqueio.Id));

        return CreatedAtAction(nameof(Listar), MapToResponse(bloqueio));
    }

    /// <summary>Remove (desativa) um bloqueio</summary>
    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> Remover(int id)
    {
        var bloqueio = await _repository.ObterPorIdAsync(id);
        if (bloqueio == null || !bloqueio.Ativo)
            return NotFound(new { message = "Bloqueio não encontrado" });

        bloqueio.Ativo = false;
        await _repository.AtualizarAsync(bloqueio);

        await _logService.RegistrarAsync(LogAtividadeHttpExtensions.CriarRegistro(
            User, AcaoLog.BloqueioRemovido,
            $"Bloqueio {DescreverAlvo(bloqueio)} de {bloqueio.DataInicio:dd/MM/yyyy HH:mm} até {bloqueio.DataFim:dd/MM/yyyy HH:mm} removido",
            "BloqueioReserva", bloqueio.Id));

        return NoContent();
    }

    /// <summary>"de todas as vagas" ou "de vaga coberta/descoberta", para os logs.</summary>
    private static string DescreverAlvo(BloqueioReserva b) =>
        b.TipoVaga == null ? "de todas as vagas" : $"de vaga {BloqueioMensagem.Descrever(b.TipoVaga.Value)}";

    private static BloqueioReservaResponseDto MapToResponse(BloqueioReserva b) => new()
    {
        Id = b.Id,
        DataInicio = b.DataInicio,
        DataFim = b.DataFim,
        Motivo = b.Motivo,
        TipoVaga = b.TipoVaga?.ToString(),
        Ativo = b.Ativo,
        CriadoPor = b.CriadoPor,
        DataCriacao = b.DataCriacao
    };
}
