using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>
/// Une ligne du tableau Finances — une par élève ayant une synthèse
/// financière (SyntheseFinanciereEleve, calculée côté serveur). Reconstruite
/// dans ce lot pour porter de vraies valeurs (plus de chaînes déjà
/// formatées) : voir la spec 2026-09-20-lot-3d-finances-design.md.
///
/// Statut : StatutPaiementEleveApi (domaine), pas un enum propre à l'écran
/// comme avant ce lot — 4 valeurs réelles (AJour/Partiel/EnRetard/Solde),
/// pas 3 inventées. Note assumée sur AJour : le calcul serveur
/// (SyntheseFinanciereCalculateur) classe aussi "AJour" un élève qui doit de
/// l'argent mais n'a encore rien payé (TotalPaye == 0) — pas seulement un
/// élève sans dette. Ce n'est pas un bug de cet écran, c'est le sens réel du
/// statut tel que le serveur le calcule aujourd'hui (aucune comparaison à
/// une date d'échéance n'existe encore).
/// </summary>
public partial class PaiementLigne : ObservableObject
{
    private static readonly CultureInfo CultureFcfa = CultureInfo.GetCultureInfo("fr-FR");

    public Guid EleveId { get; }
    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }
    public string Classe { get; }
    public decimal TotalPaye { get; }
    public decimal TotalDu { get; }
    public decimal SoldeRestant { get; }
    public DateTime? Echeance { get; }
    public StatutPaiementEleveApi Statut { get; }

    /// <summary>Colonne "Payé / Dû", ex. "60 000 / 60 000 FCFA".</summary>
    public string PayeDuLibelle => $"{Formater(TotalPaye)} / {Formater(TotalDu)} FCFA";

    /// <summary>Colonne "Solde", ex. "0 FCFA".</summary>
    public string SoldeLibelle => $"{Formater(SoldeRestant)} FCFA";

    /// <summary>Colonne "Échéance" : "Réglée" si plus aucun solde, sinon la
    /// date de l'échéance non soldée la plus proche (ou "—" si aucune date
    /// connue).</summary>
    public string EcheanceLibelle => SoldeRestant <= 0m
        ? "Réglée"
        : Echeance?.ToString("d MMM yyyy", CultureFcfa) ?? "—";

    public string StatutLibelle => Statut switch
    {
        StatutPaiementEleveApi.AJour => "À jour",
        StatutPaiementEleveApi.Partiel => "Partiel",
        StatutPaiementEleveApi.EnRetard => "En retard",
        StatutPaiementEleveApi.Solde => "Soldé",
        _ => string.Empty,
    };

    /// <summary>AJour et Solde sont tous deux un "bon état" (rien à
    /// signaler) — voir la décision 2 du brief de cette tâche.</summary>
    public bool EstBonEtat => Statut is StatutPaiementEleveApi.AJour or StatutPaiementEleveApi.Solde;

    public bool EstPartiel => Statut == StatutPaiementEleveApi.Partiel;

    public bool EstEnRetard => Statut == StatutPaiementEleveApi.EnRetard;

    /// <summary>Condition de visibilité de l'item "Voir le reçu" du dropdown : visible seulement si au moins un paiement a été enregistré.</summary>
    public bool EstPaye => TotalPaye > 0m;

    /// <summary>Condition de visibilité de l'item "Envoyer un rappel" du dropdown : visible seulement si le paiement n'est pas à jour.</summary>
    public bool EstNonAJour => Statut != StatutPaiementEleveApi.AJour;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public PaiementLigne(
        Guid eleveId, string nom, string initiales, string matricule, string classe,
        decimal totalPaye, decimal totalDu, decimal soldeRestant, DateTime? echeance, StatutPaiementEleveApi statut)
    {
        EleveId = eleveId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        Classe = classe;
        TotalPaye = totalPaye;
        TotalDu = totalDu;
        SoldeRestant = soldeRestant;
        Echeance = echeance;
        Statut = statut;
    }

    private static string Formater(decimal montant) => montant.ToString("N0", CultureFcfa).Replace(' ', ' ');
}
