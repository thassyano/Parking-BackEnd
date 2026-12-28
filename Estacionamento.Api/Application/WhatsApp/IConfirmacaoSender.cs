using Estacionamento.Api.Domain.Entities;

namespace Estacionamento.Api.Application.WhatsApp;

/// <summary>Envia ao cliente o pedido de confirmação da reserva. Retorna true só se o provedor aceitou a mensagem.</summary>
public interface IConfirmacaoSender
{
    Task<bool> EnviarAsync(Reserva reserva, ConfiguracaoEstacionamento config);
}
