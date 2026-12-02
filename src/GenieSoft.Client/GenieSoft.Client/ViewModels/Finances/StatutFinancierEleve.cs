using System;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>Statut financier d'un élève (« À jour », « En retard », « Impayé »), UNE SEULE définition partagée par le tableau Finances (PaiementLigne) et la Fiche Élève
/// (RAPPORT.md §106) : l'ancien commentaire de la fiche demandait de « garder synchronisé » deux copies, ce qui est la définition même d'un défaut en attente.
/// « À jour » tant que rien n'est dû ou que la prochaine échéance n'est pas dépassée ; « En retard » si un paiement partiel existe malgré une échéance dépassée ; « Impayé » sinon.</summary>
public static class StatutFinancierEleve
{
    /// <param name="solde">Reste à payer, tous frais confondus (0 si tout est soldé).</param>
    /// <param name="totalPaye">Total déjà réglé.</param>
    /// <param name="prochaineEcheance">Échéance la plus proche parmi les frais non soldés, ou null.</param>
    /// <param name="aujourdHui">Date de référence (injectée pour les tests).</param>
    public static StatutPaiementCalcule Calculer(decimal solde, decimal totalPaye, DateTime? prochaineEcheance, DateTime aujourdHui)
    {
        var echeanceDepassee = GenieSoft.Domain.Common.SituationPaiement.EstEnRetard(solde, prochaineEcheance, aujourdHui);
        if (solde <= 0 || !echeanceDepassee)
        {
            return StatutPaiementCalcule.AJour;
        }

        return totalPaye > 0 ? StatutPaiementCalcule.EnRetard : StatutPaiementCalcule.Impaye;
    }
}
