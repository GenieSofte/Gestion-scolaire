namespace GenieSoft.Application.Common.Exceptions;

/// <summary>Levée par AuthentifierUtilisateurHandler quand l'établissement de
/// l'utilisateur est suspendu — avant même la vérification du mot de passe, même
/// position que CompteDesactiveException (voir docs/superpowers/specs/
/// 2026-10-13-suspension-etablissement-design.md).</summary>
public sealed class EtablissementSuspenduException(string motif)
    : Exception($"Établissement suspendu : {motif}")
{
    public string Motif { get; } = motif;
}
