using Estacionamento.Api.Domain.Entities;

namespace Estacionamento.Api.Helpers;

public static class BloqueioMensagem
{
    /// <summary>
    /// Texto mostrado ao cliente quando o período pedido cai num bloqueio de reservas online.
    /// Quando o bloqueio é de um tipo de vaga, a mensagem diz qual (a menos que mencionarTipo seja false).
    /// </summary>
    public static string Montar(BloqueioReserva b, bool mencionarTipo = true)
    {
        var alvo = mencionarTipo && b.TipoVaga != null
            ? $"Reservas online de vaga {Descrever(b.TipoVaga.Value)} indisponíveis"
            : "Reservas online indisponíveis";

        return $"{alvo} de {b.DataInicio:dd/MM/yyyy HH:mm} até {b.DataFim:dd/MM/yyyy HH:mm}. " +
            "Para reservar nesse período, entre em contato com o estacionamento.";
    }

    /// <summary>Nome do tipo de vaga em minúsculas, para uso em frases e logs.</summary>
    public static string Descrever(TipoVaga tipo) => tipo == TipoVaga.Coberta ? "coberta" : "descoberta";
}
