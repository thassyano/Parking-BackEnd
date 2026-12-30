using Estacionamento.Api.Application.DTOs;
using Estacionamento.Api.Application.Services;
using Estacionamento.Api.Domain.Entities;
using Estacionamento.Api.Infrastructure.Data;
using Estacionamento.Api.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Estacionamento.Api.Tests;

public class CaixaServiceTests
{
    private static readonly DateTime Inicio = new(2026, 12, 28, 7, 0, 0);
    private static readonly DateTime Fim = new(2026, 12, 28, 18, 0, 59);

    private static async Task<FechamentoCaixaResponseDto> Fechar(params Reserva[] reservas)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new AppDbContext(options);
        context.Reservas.AddRange(reservas);
        await context.SaveChangesAsync();

        var service = new CaixaService(new ReservaRepository(context));
        return await service.GerarFechamentoAsync(new FiltroFechamentoCaixaDto { DataInicio = Inicio, DataFim = Fim });
    }

    private static Reserva Paga(DateTime entrada, DateTime pagamento, FormaPagamento forma, decimal valor) => new()
    {
        NomeCliente = "Cliente",
        TelefoneCliente = "11999999999",
        DataEntrada = entrada,
        DataCheckin = entrada,
        DataCheckout = pagamento,
        DataPagamento = pagamento,
        FormaPagamento = forma,
        ValorFinal = valor,
        Pago = true,
        Status = StatusReserva.CheckoutRealizado
    };

    [Fact]
    public async Task Soma_pagamento_do_turno_mesmo_com_entrada_em_dia_anterior()
    {
        var resultado = await Fechar(Paga(Inicio.AddDays(-3), Inicio.AddHours(2), FormaPagamento.Pix, 90m));

        Assert.Equal(90m, resultado.ReceitaTotal);
        Assert.Equal(90m, resultado.ReceitaPix);
        Assert.Equal(1, resultado.ReservasPagas);
        Assert.Single(resultado.Saidas);
        Assert.Equal(0, resultado.TotalReservas);
        Assert.Empty(resultado.Reservas);
    }

    [Fact]
    public async Task Nao_soma_pagamento_feito_fora_do_turno()
    {
        var resultado = await Fechar(Paga(Inicio.AddHours(1), Fim.AddHours(1), FormaPagamento.Dinheiro, 50m));

        Assert.Equal(0m, resultado.ReceitaTotal);
        Assert.Empty(resultado.Saidas);
        Assert.Equal(1, resultado.TotalReservas);
        Assert.Equal(1, resultado.CheckinsRealizados);
    }

    [Fact]
    public async Task Separa_receita_por_forma_de_pagamento_incluindo_os_limites_do_turno()
    {
        var resultado = await Fechar(
            Paga(Inicio.AddDays(-1), Inicio, FormaPagamento.Pix, 10m),
            Paga(Inicio.AddDays(-1), Inicio.AddHours(3), FormaPagamento.Cartao, 20m),
            Paga(Inicio.AddDays(-1), Fim, FormaPagamento.Dinheiro, 30m));

        Assert.Equal(10m, resultado.ReceitaPix);
        Assert.Equal(20m, resultado.ReceitaCartao);
        Assert.Equal(30m, resultado.ReceitaDinheiro);
        Assert.Equal(60m, resultado.ReceitaTotal);
    }

    [Fact]
    public async Task Conta_checkin_antecipado_sem_contar_como_entrada_prevista()
    {
        var resultado = await Fechar(new Reserva
        {
            NomeCliente = "Cliente",
            TelefoneCliente = "11999999999",
            DataEntrada = Fim.AddDays(1),
            DataCheckin = Inicio.AddHours(1),
            Status = StatusReserva.CheckinRealizado
        });

        Assert.Equal(1, resultado.CheckinsRealizados);
        Assert.Equal(0, resultado.TotalReservas);
        Assert.Single(resultado.Reservas);
    }
}
