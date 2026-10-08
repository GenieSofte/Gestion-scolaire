using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels;

/// <summary>Position du filtre par statut (chips "Tous"/"Détectés"/"En
/// analyse"/"Résolus"/"Ignorés" — voir
/// docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md).
/// "Tous" n'a pas d'équivalent dans StatutConflitApi (aucun filtre serveur
/// envoyé dans ce cas) — même patron que FiltreStatutEleve
/// (ElevesListeViewModel).</summary>
public enum FiltreStatutConflit { Tous, Detecte, EnAnalyse, Resolu, Ignore }

/// <summary>Traduit JournalConflitApiDto.NomTable (dérivé de
/// Type.Name.ToLowerInvariant() côté serveur, voir
/// GenieSoft.Domain.Common.EntitesSynchronisables — PAS un nom snake_case
/// avec underscores) en libellé français affichable. Sous-ensemble volontaire
/// des tables synchronisables les plus susceptibles de produire un conflit
/// réel (élèves, notes, présences, finances...) : toute table absente de
/// cette table de correspondance affiche NomTable tel quel (collapse
/// honnête, décision actée en spec — jamais d'exception, jamais de texte
/// générique inventé).</summary>
public static class LibellesTablesConflit
{
    private static readonly Dictionary<string, string> Libelles = new()
    {
        ["eleve"] = "Élève",
        ["note"] = "Note",
        ["presence"] = "Présence",
        ["inscription"] = "Inscription",
        ["paiement"] = "Paiement",
        ["classe"] = "Classe",
        ["enseignant"] = "Enseignant",
        ["utilisateur"] = "Utilisateur",
        ["evaluation"] = "Évaluation",
        ["bulletin"] = "Bulletin",
        ["tuteur"] = "Tuteur",
        ["echeancier"] = "Échéancier",
        ["recu"] = "Reçu",
        ["sanction"] = "Sanction",
        ["incidentdisciplinaire"] = "Incident disciplinaire",
        ["autorisationsortie"] = "Autorisation de sortie",
        ["documenteleve"] = "Document élève",
        ["affectationenseignant"] = "Affectation enseignant",
        ["matiere"] = "Matière",
        ["creneauedt"] = "Créneau d'emploi du temps",
    };

    public static string ObtenirLibelle(string nomTable) => Libelles.GetValueOrDefault(nomTable, nomTable);
}

/// <summary>Une ligne de conflit de synchronisation prête à l'affichage
/// (AnomaliesSynchronisationView) — projection de JournalConflitApiDto.
/// DonneesConflit/AppareilSourceXId ne sont jamais projetés ici : hors
/// périmètre explicite de cette V1 (pas d'écran de comparaison, voir la
/// spec). Mutable (Statut/ResoluLeAffiche) : ResoudreCommand/IgnorerCommand
/// (AnomaliesSynchronisationViewModel) mettent à jour la ligne concernée
/// après succès sans recharger toute la liste.</summary>
public sealed partial class AnomalieConflitLigne : ObservableObject
{
    public Guid Id { get; }
    public string TableAffichee { get; }
    public string EnregistrementIdAffiche { get; }

    /// <summary>Identifiant complet (RAPPORT.md §77) — jamais affiché
    /// directement (EnregistrementIdAffiche le tronque), disponible via
    /// l'infobulle posée sur la colonne "Enregistrement" pour qui a besoin
    /// de le recouper avec un ticket ou un journal technique.</summary>
    public string EnregistrementIdComplet { get; }

    public string DetecteLeAffiche { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatutAffiche))]
    [NotifyPropertyChangedFor(nameof(ActionsVisibles))]
    [NotifyPropertyChangedFor(nameof(EstDetecte))]
    [NotifyPropertyChangedFor(nameof(EstEnAnalyse))]
    [NotifyPropertyChangedFor(nameof(EstResolu))]
    [NotifyPropertyChangedFor(nameof(EstIgnore))]
    public partial StatutConflitApi Statut { get; set; }

    [ObservableProperty]
    public partial string? ResoluLeAffiche { get; set; }

    /// <summary>Un Résoudre/Ignorer est en cours sur CETTE ligne (RAPPORT.md
    /// §77) — désactive les deux boutons pendant l'appel réseau, pour
    /// empêcher un double-clic et donner un retour visuel (Classes.loading,
    /// voir AnomaliesSynchronisationView.axaml).</summary>
    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    public string StatutAffiche => Statut switch
    {
        StatutConflitApi.Detecte => "Détecté",
        StatutConflitApi.EnAnalyse => "En analyse",
        StatutConflitApi.Resolu => "Résolu",
        StatutConflitApi.Ignore => "Ignoré",
        _ => Statut.ToString(),
    };

    /// <summary>Boutons "Résoudre"/"Ignorer" visibles seulement pour un
    /// conflit encore actionnable (Détecté/En analyse) — décision actée en
    /// spec.</summary>
    public bool ActionsVisibles => Statut is StatutConflitApi.Detecte or StatutConflitApi.EnAnalyse;

    public bool EstDetecte => Statut == StatutConflitApi.Detecte;
    public bool EstEnAnalyse => Statut == StatutConflitApi.EnAnalyse;
    public bool EstResolu => Statut == StatutConflitApi.Resolu;
    public bool EstIgnore => Statut == StatutConflitApi.Ignore;

    public AnomalieConflitLigne(
        Guid id, string tableAffichee, string enregistrementIdAffiche, string enregistrementIdComplet,
        StatutConflitApi statut, string detecteLeAffiche, string? resoluLeAffiche)
    {
        Id = id;
        TableAffichee = tableAffichee;
        EnregistrementIdAffiche = enregistrementIdAffiche;
        EnregistrementIdComplet = enregistrementIdComplet;
        Statut = statut;
        DetecteLeAffiche = detecteLeAffiche;
        ResoluLeAffiche = resoluLeAffiche;
    }
}
