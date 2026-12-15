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
        // §225 : les tables que le serveur refuse avec un message propre (PousserChangementsHandler).
        ["photoeleve"] = "Photo d'élève",
        ["cartescolaire"] = "Carte scolaire",
        ["visuelofficiel"] = "Visuel de l'établissement",
        ["remboursement"] = "Remboursement",
        ["anneescolaire"] = "Année scolaire",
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
    /// <summary>Le nom lu sur le poste (élève, classe…), sinon l'identifiant tronqué (RAPPORT.md §77, §225).</summary>
    public string EnregistrementAffiche { get; }

    /// <summary>Infobulle de la colonne "Enregistrement" : le nom en entier (la colonne le coupe quand elle est étroite), puis
    /// l'identifiant complet, pour qui a besoin de le recouper avec un ticket ou un journal technique (RAPPORT.md §77).</summary>
    public string InfobulleEnregistrement { get; }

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
        Guid id, string tableAffichee, string enregistrementAffiche, string infobulleEnregistrement,
        StatutConflitApi statut, string detecteLeAffiche, string? resoluLeAffiche)
    {
        Id = id;
        TableAffichee = tableAffichee;
        EnregistrementAffiche = enregistrementAffiche;
        InfobulleEnregistrement = infobulleEnregistrement;
        Statut = statut;
        DetecteLeAffiche = detecteLeAffiche;
        ResoluLeAffiche = resoluLeAffiche;
    }
}
