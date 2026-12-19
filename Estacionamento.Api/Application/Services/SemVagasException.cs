namespace Estacionamento.Api.Application.Services;

/// <summary>
/// Não há vaga no dia pedido. Herda de InvalidOperationException para que os fluxos que já tratam
/// essa exceção (online, edição) continuem respondendo 400; o fluxo presencial a converte em 409 SEM_VAGAS.
/// </summary>
public class SemVagasException : InvalidOperationException
{
    public SemVagasException(string message) : base(message) { }
}
