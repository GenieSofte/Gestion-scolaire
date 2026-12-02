namespace GenieSoft.Domain.Enums;

public enum StatutEcheancier
{
    Actif,
    Solde,
    /// <summary>Jamais enregistré (Finances, Travail 1d) : calculé à la lecture par SituationPaiement.EstEnRetard.</summary>
    EnRetard
}
