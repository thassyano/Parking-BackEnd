using Estacionamento.Api.Application.DTOs;
using Estacionamento.Api.Application.Services;
using Estacionamento.Api.Domain.Entities;
using Estacionamento.Api.Infrastructure.Data;
using Estacionamento.Api.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Estacionamento.Api.Tests;

public class ReservaExcedenteTests
{
    private static readonly DateTime Entrada = new(2027, 1, 10, 8, 0, 0);

    private static AppDbContext NovoContexto() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    private static ReservaService Servico(AppDbContext c) => new(
        new ReservaRepository(c), new PrecoRepository(c),
        new ConfiguracaoRepository(c), new BloqueioReservaRepository(c));

    private static Reserva Nova(TipoVaga vaga, bool excedente = false) => new()
    {
        NomeCliente = "Cliente",
        TelefoneCliente = "11999999999",
        PlacaVeiculo = "ABC1D23",
        TipoVaga = vaga,
        DataEntrada = Entrada,
        DataCheckin = Entrada,
        DataSaidaPrevista = Entrada.AddDays(2),
        ValorDiaria = 35m,
        ValorTotal = 70m,
        ValorFinal = 70m,
        Status = StatusReserva.CheckinRealizado,
        Excedente = excedente
    };

    /// <summary>Uma vaga coberta, já ocupada, e um carro na descoberta.</summary>
    private static async Task<Reserva> CenarioCobertaLotada(AppDbContext c)
    {
        c.Configuracoes.Add(new ConfiguracaoEstacionamento { TotalVagasCoberta = 1, TotalVagasDescoberta = 5 });
        c.Precos.Add(new Preco { TipoVaga = TipoVaga.Coberta, ValorDiaria = 45m, Ativo = true });
        c.Precos.Add(new Preco { TipoVaga = TipoVaga.Descoberta, ValorDiaria = 35m, Ativo = true });
        c.Reservas.Add(Nova(TipoVaga.Coberta));
        var carro = Nova(TipoVaga.Descoberta);
        c.Reservas.Add(carro);
        await c.SaveChangesAsync();
        return carro;
    }

    private static EditarReservaAdminDto Troca(string vaga, bool permitir) => new()
    {
        NomeCliente = "Cliente",
        TelefoneCliente = "11999999999",
        PlacaVeiculo = "ABC1D23",
        TipoVaga = vaga,
        PermitirExcedente = permitir
    };

    [Fact]
    public async Task Troca_para_vaga_lotada_sem_confirmacao_e_recusada()
    {
        await using var c = NovoContexto();
        var carro = await CenarioCobertaLotada(c);

        await Assert.ThrowsAsync<SemVagasException>(
            () => Servico(c).EditarAdminAsync(carro.Id, Troca("Coberta", permitir: false)));

        Assert.Equal(TipoVaga.Descoberta, carro.TipoVaga);
        Assert.False(carro.Excedente);
    }

    [Fact]
    public async Task Troca_confirmada_marca_excedente_e_recalcula_o_valor()
    {
        await using var c = NovoContexto();
        var carro = await CenarioCobertaLotada(c);

        var resultado = await Servico(c).EditarAdminAsync(carro.Id, Troca("Coberta", permitir: true));

        Assert.NotNull(resultado);
        Assert.True(resultado.Excedente);
        Assert.Equal("Coberta", resultado.TipoVaga);
        Assert.Equal(90m, resultado.ValorFinal);
    }

    [Fact]
    public async Task Voltar_para_vaga_livre_remove_a_marca_de_excedente()
    {
        await using var c = NovoContexto();
        var carro = await CenarioCobertaLotada(c);
        await Servico(c).EditarAdminAsync(carro.Id, Troca("Coberta", permitir: true));

        var resultado = await Servico(c).EditarAdminAsync(carro.Id, Troca("Descoberta", permitir: false));

        Assert.NotNull(resultado);
        Assert.False(resultado.Excedente);
        Assert.Equal(70m, resultado.ValorFinal);
    }
}
