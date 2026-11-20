using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>Statut de paiement affiché (badge), calculé EN DIRECT côté
/// client — jamais lu depuis StatutPaiementEleveApi (voir sa remarque de
/// tête : la valeur EnRetard qu'il porte n'est en réalité jamais produite
/// par le serveur, exactement le même défaut que StatutJustification.
/// NonJustifiee corrigé pour Présences le 2026-09-20). "À jour" couvre à la
/// fois "rien dû"/"tout payé" ET "solde restant mais échéance pas encore
/// dépassée" ; "En retard" = échéance dépassée avec un paiement partiel ;
/// "Impayé" = échéance dépassée sans aucun paiement.</summary>
public enum StatutPaiementCalcule
{
    AJour,
    EnRetard,
    Impaye,
}

/// <summary>
/// Une ligne du tableau Finances, construite à partir d'une vraie synthèse
/// financière d'élève (GET /api/syntheses-financieres), croisée avec les
/// échéanciers réels (GET /api/echeanciers, pour l'échéance la plus proche
/// parmi ceux non soldés) et les élèves/classes déjà chargés.
/// </summary>
public partial class PaiementLigne : ObservableObject
{
    public Guid EleveId { get; }
    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }
    public string Classe { get; }
    public decimal TotalDu { get; }
    public decimal TotalPaye { get; }
    public decimal Solde { get; }

    /// <summary>Somme des réductions accordées sur les échéanciers de cet élève
    /// (2026-10-07, audit dédié) — <see cref="TotalDu"/> est déjà net de cette
    /// somme ; conservée séparément uniquement pour l'affichage/traçabilité.</summary>
    public decimal TotalReduction { get; }

    public bool ARecuUneReduction => TotalReduction > 0;

    public string ReductionLibelle => $"Réduction : -{FormaterFcfa(TotalReduction)} FCFA";

    /// <summary>Échéance la plus proche parmi les échéanciers non soldés de
    /// cet élève, ou null s'il n'en a aucune (ou aucun échéancier).</summary>
    public DateTime? EcheanceProchaine { get; }

    /// <summary>Identifiant du dernier reçu (non annulé) émis pour cet
    /// élève, ou null s'il n'en a aucun — pilote <see cref="EstPaye"/> et
    /// "Voir le reçu".</summary>
    public Guid? DernierRecuId { get; }

    public string PayeDuLibelle => $"{FormaterFcfa(TotalPaye)} / {FormaterFcfa(TotalDu)} FCFA";
    public string SoldeLibelle => $"{FormaterFcfa(Solde)} FCFA";

    /// <summary>Colonne « Payé » (RAPPORT.md §157) : le montant payé, « sur » le dû en dessous, et la part payée pour la barre.</summary>
    public string PayeLibelle => $"{FormaterFcfa(TotalPaye)} FCFA";
    public string SurDuLibelle => $"sur {FormaterFcfa(TotalDu)} FCFA";
    public double PourcentagePaye => TotalDu <= 0 ? 100 : (double)Math.Min(100m, TotalPaye * 100m / TotalDu);

    /// <summary>Reste et échéance en rouge dès qu'une échéance est dépassée (En retard ou Impayé).</summary>
    public bool EstEchu => Statut != StatutPaiementCalcule.AJour;

    public string EcheanceAffichee => Solde <= 0
        ? "Réglée"
        : EcheanceProchaine is { } date ? date.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR")) : "—";

    public StatutPaiementCalcule Statut => StatutFinancierEleve.Calculer(Solde, TotalPaye, EcheanceProchaine, DateTime.Today);

    public string StatutLibelle => Statut switch
    {
        StatutPaiementCalcule.AJour => "À jour",
        StatutPaiementCalcule.EnRetard => "En retard",
        StatutPaiementCalcule.Impaye => "Impayé",
        _ => string.Empty,
    };

    public bool EstAJour => Statut == StatutPaiementCalcule.AJour;
    public bool EstEnRetard => Statut == StatutPaiementCalcule.EnRetard;
    public bool EstImpaye => Statut == StatutPaiementCalcule.Impaye;

    /// <summary>Condition de visibilité de l'item "Voir le reçu" du
    /// dropdown : visible seulement si au moins un paiement a été
    /// enregistré.</summary>
    public bool EstPaye => TotalPaye > 0;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public PaiementLigne(
        Guid eleveId, string nom, string initiales, string matricule, string classe,
        decimal totalDu, decimal totalPaye, decimal solde, DateTime? echeanceProchaine, Guid? dernierRecuId,
        decimal totalReduction = 0m)
    {
        EleveId = eleveId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        Classe = classe;
        TotalDu = totalDu;
        TotalPaye = totalPaye;
        Solde = solde;
        EcheanceProchaine = echeanceProchaine;
        DernierRecuId = dernierRecuId;
        TotalReduction = totalReduction;
    }

    /// <summary>Espace normal (U+0020) comme séparateur de milliers, pas
    /// l'espace insécable de la culture fr-FR de .NET — même convention que
    /// partout ailleurs dans ce projet (voir ElevesFicheViewModel).</summary>
    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
}
