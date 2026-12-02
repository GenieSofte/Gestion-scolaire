namespace GenieSoft.Domain.Enums;

/// <summary>État administratif d'un frais d'élève (Finances, Travail 1b), décidé par l'école. La situation de paiement (à jour, en retard,
/// impayé) se calcule à part, à partir des paiements et de la date limite.</summary>
public enum EtatEcheancier
{
    Actif,
    Annule,
    Exonere
}
