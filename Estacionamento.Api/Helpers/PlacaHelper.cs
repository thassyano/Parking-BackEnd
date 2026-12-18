using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Estacionamento.Api.Helpers;

/// <summary>
/// Padrão único de placa no sistema: 7 caracteres, só letras e números, em maiúsculas,
/// sem espaço, hífen ou qualquer caractere especial (antiga ABC1234 ou Mercosul ABC1D23).
/// </summary>
public static class PlacaHelper
{
    private static readonly Regex Formato = new(
        @"^(?:[A-Z]{3}[0-9]{4}|[A-Z]{3}[0-9][A-Z][0-9]{2})$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Remove tudo que não for letra ou número e converte para maiúsculas. Usado em buscas e comparações.</summary>
    public static string Normalizar(string? placa) =>
        new string((placa ?? string.Empty).Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpperInvariant();

    /// <summary>Verdadeiro quando a placa já está no padrão (sem espaço/caractere especial) e no formato válido.</summary>
    public static bool EhValida(string? placa) =>
        !string.IsNullOrEmpty(placa) && Formato.IsMatch(placa.ToUpperInvariant());
}

/// <summary>
/// Rejeita placas com espaço, hífen ou qualquer caractere especial (inclusive no começo ou no fim)
/// ou fora do formato ABC1234 / ABC1D23. Valor vazio é aceito: a obrigatoriedade fica com <c>[Required]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class PlacaVeiculoAttribute : ValidationAttribute
{
    public const string Mensagem =
        "Placa inválida. Use só letras e números, sem espaço ou caractere especial (ex.: ABC1234 ou ABC1D23).";

    public PlacaVeiculoAttribute() : base(Mensagem) { }

    public override bool IsValid(object? value) =>
        value is not string texto || texto.Length == 0 || PlacaHelper.EhValida(texto);
}
