using System.Text.RegularExpressions;

namespace GenieSoft.Application.ReferentielPays.Common;

/// <summary>Code ISO du pays : deux ou trois lettres, sans tenir compte de la casse ni des espaces autour (« ne » devient « NE »).</summary>
public static class CodePays
{
    private static readonly Regex Format = new("^[A-Z]{2,3}$", RegexOptions.Compiled);

    public static string Normaliser(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    public static bool EstValide(string? code) => Format.IsMatch(Normaliser(code));
}
