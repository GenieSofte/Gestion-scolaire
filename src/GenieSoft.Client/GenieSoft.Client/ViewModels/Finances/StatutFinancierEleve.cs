using System;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>Statut financier d'un élève (« À jour », « En retard », « Impayé »), UNE SEULE définition partagée par le tableau Finances (PaiementLigne) et la Fiche Élève
/// (RAPPORT.md §106) : l'ancien commentaire de la fiche demandait de « garder synchronisé » deux copies, ce qui est la définition même d'un défaut en attente.
/// Finances, Travail 2 (§3.4) : « En retard » dès que la plus ancienne date limite non soldée est dépassée ; « Impayé » après plus de 30 jours de retard.
/// Un paiement partiel n'y change rien.</summary>
public static class StatutFinancierEleve
{
    /// <param name="solde">Reste à payer, tous frais confondus (0 si tout est soldé).</param>
    /// <param name="totalPaye">Total déjà réglé.</param>
    /// <param name="prochaineEcheance">Échéance la plus proche parmi les frais non soldés, ou null.</param>
    /// <param name="aujourdHui">Date de référence (injectée pour les tests).</param>
    public static StatutPaiementCalcule Calculer(decimal solde, decimal totalPaye, DateTime? prochaineEcheance, DateTime aujourdHui)
    {
        _ = totalPaye; // gardé pour les appelants : avant le Travail 2, il distinguait l'impayé.
        if (GenieSoft.Domain.Common.SituationPaiement.EstImpaye(solde, prochaineEcheance, aujourdHui)) return StatutPaiementCalcule.Impaye;
        return GenieSoft.Domain.Common.SituationPaiement.EstEnRetard(solde, prochaineEcheance, aujourdHui) ? StatutPaiementCalcule.EnRetard : StatutPaiementCalcule.AJour;
    }
}
