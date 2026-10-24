namespace GenieSoft.Domain.Interfaces;

/// <summary>Tire une série de codes de secours (voir Regles.CodesSecours), au hasard cryptographique.</summary>
public interface IGenerateurCodesSecours
{
    /// <summary>Codes bruts (sans tirets), tous distincts.</summary>
    IReadOnlyList<string> Generer(int nombre);
}
