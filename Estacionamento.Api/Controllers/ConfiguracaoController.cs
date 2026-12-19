using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Estacionamento.Api.Application.DTOs;
using Estacionamento.Api.Application.Services;
using Estacionamento.Api.Domain.Entities;
using Estacionamento.Api.Helpers;
using Estacionamento.Api.Infrastructure.Repositories;

namespace Estacionamento.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AdminRoles.AdminMaster)]
public class ConfiguracaoController : ControllerBase
{
    private readonly IConfiguracaoRepository _configuracaoRepository;
    private readonly ILogAtividadeService _logService;

    public ConfiguracaoController(IConfiguracaoRepository configuracaoRepository, ILogAtividadeService logService)
    {
        _configuracaoRepository = configuracaoRepository;
        _logService = logService;
    }

    [HttpGet]
    public async Task<IActionResult> Obter()
    {
        var config = await _configuracaoRepository.ObterAsync();
        if (config == null)
            return NotFound(new { message = "Configuração não encontrada. Execute o seed primeiro." });

        return Ok(MapToResponse(config));
    }

    [HttpPut]
    public async Task<IActionResult> Atualizar([FromBody] AtualizarConfiguracaoDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var config = await _configuracaoRepository.ObterAsync() ?? new ConfiguracaoEstacionamento();
        var antes = Instantaneo(config);

        if (dto.NomeEstacionamento != null) config.NomeEstacionamento = dto.NomeEstacionamento;
        if (dto.Endereco != null) config.Endereco = dto.Endereco;
        if (dto.Contato != null) config.Contato = dto.Contato;
        if (dto.Cnpj != null) config.Cnpj = dto.Cnpj;
        if (dto.TotalVagasCoberta.HasValue) config.TotalVagasCoberta = dto.TotalVagasCoberta.Value;
        if (dto.TotalVagasDescoberta.HasValue) config.TotalVagasDescoberta = dto.TotalVagasDescoberta.Value;
        if (dto.ValorTraslado.HasValue) config.ValorTraslado = dto.ValorTraslado.Value;
        if (dto.TrasladoGratisAPartirDiarias.HasValue) config.TrasladoGratisAPartirDiarias = dto.TrasladoGratisAPartirDiarias.Value;
        if (dto.TelefoneWhatsApp != null) config.TelefoneWhatsApp = dto.TelefoneWhatsApp;
        if (dto.MensagemWhatsApp != null) config.MensagemWhatsApp = dto.MensagemWhatsApp;
        if (dto.EvolutionApiUrl != null) config.EvolutionApiUrl = dto.EvolutionApiUrl;
        if (dto.EvolutionApiKey != null) config.EvolutionApiKey = dto.EvolutionApiKey;
        if (dto.EvolutionInstanceName != null) config.EvolutionInstanceName = dto.EvolutionInstanceName;
        if (dto.UrlConfirmacaoFrontend != null) config.UrlConfirmacaoFrontend = dto.UrlConfirmacaoFrontend;
        if (dto.HorasAntecedenciaConfirmacao.HasValue) config.HorasAntecedenciaConfirmacao = dto.HorasAntecedenciaConfirmacao.Value;

        var atualizada = await _configuracaoRepository.CriarOuAtualizarAsync(config);

        var alteracoes = DescreverAlteracoes(antes, Instantaneo(atualizada));
        if (alteracoes.Count > 0)
        {
            await _logService.RegistrarAsync(LogAtividadeHttpExtensions.CriarRegistro(
                User, AcaoLog.ConfiguracaoAtualizada,
                "Configurações alteradas: " + string.Join("; ", alteracoes),
                "Configuracao", atualizada.Id));
        }

        return Ok(MapToResponse(atualizada));
    }

    /// <summary>Campos que entram no log (valor mostrado "antes → depois"). Segredos não são gravados em claro.</summary>
    private static Dictionary<string, string?> Instantaneo(ConfiguracaoEstacionamento c) => new()
    {
        ["Nome"] = c.NomeEstacionamento,
        ["Endereço"] = c.Endereco,
        ["Contato"] = c.Contato,
        ["CNPJ"] = c.Cnpj,
        ["Vagas cobertas"] = c.TotalVagasCoberta.ToString(),
        ["Vagas descobertas"] = c.TotalVagasDescoberta.ToString(),
        ["Valor do traslado"] = c.ValorTraslado.ToString("N2"),
        ["Traslado grátis a partir de (diárias)"] = c.TrasladoGratisAPartirDiarias.ToString(),
        ["WhatsApp"] = c.TelefoneWhatsApp,
        ["Mensagem do WhatsApp"] = c.MensagemWhatsApp,
        ["URL da Evolution API"] = c.EvolutionApiUrl,
        ["Chave da Evolution API"] = string.IsNullOrEmpty(c.EvolutionApiKey) ? null : "(definida)",
        ["Instância da Evolution"] = c.EvolutionInstanceName,
        ["URL de confirmação"] = c.UrlConfirmacaoFrontend,
        ["Horas de antecedência da confirmação"] = c.HorasAntecedenciaConfirmacao.ToString()
    };

    private static List<string> DescreverAlteracoes(Dictionary<string, string?> antes, Dictionary<string, string?> depois)
    {
        static string Fmt(string? v) => string.IsNullOrEmpty(v) ? "(vazio)" : v.Length > 60 ? v[..60] + "…" : v;

        return depois
            .Where(kv => antes.TryGetValue(kv.Key, out var anterior) && anterior != kv.Value)
            .Select(kv => $"{kv.Key}: {Fmt(antes[kv.Key])} → {Fmt(kv.Value)}")
            .ToList();
    }

    private static ConfiguracaoResponseDto MapToResponse(ConfiguracaoEstacionamento c) => new()
    {
        Id = c.Id,
        NomeEstacionamento = c.NomeEstacionamento,
        Endereco = c.Endereco,
        Contato = c.Contato,
        Cnpj = c.Cnpj,
        TotalVagasCoberta = c.TotalVagasCoberta,
        TotalVagasDescoberta = c.TotalVagasDescoberta,
        ValorTraslado = c.ValorTraslado,
        TrasladoGratisAPartirDiarias = c.TrasladoGratisAPartirDiarias,
        TelefoneWhatsApp = c.TelefoneWhatsApp,
        MensagemWhatsApp = c.MensagemWhatsApp,
        EvolutionApiUrl = c.EvolutionApiUrl,
        EvolutionInstanceName = c.EvolutionInstanceName,
        EvolutionConfigurada = !string.IsNullOrEmpty(c.EvolutionApiUrl)
            && !string.IsNullOrEmpty(c.EvolutionApiKey)
            && !string.IsNullOrEmpty(c.EvolutionInstanceName),
        UrlConfirmacaoFrontend = c.UrlConfirmacaoFrontend,
        HorasAntecedenciaConfirmacao = c.HorasAntecedenciaConfirmacao,
        DataAtualizacao = c.DataAtualizacao
    };
}
