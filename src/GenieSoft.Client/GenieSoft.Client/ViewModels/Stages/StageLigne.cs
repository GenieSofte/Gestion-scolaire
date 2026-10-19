using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Stages;

/// <summary>Statut d'un stage — jamais stocké (aucun champ "Statut" côté
/// Stage.cs), toujours dérivé de DateDebut/DateFin/NoteFinale à l'affichage :
/// un champ dupliqué à garder synchronisé n'apporterait qu'un risque
/// d'incohérence pour rien (même principe que EmploiDuTempsViewModel).</summary>
public enum StatutStage
{
    AVenir,
    EnCours,
    TermineSansNote,
    Evalue,
}

/// <summary>Une classe, un élève ou un enseignant sélectionnable dans un
/// ComboBox du module Stages (Id, Nom déjà résolu).</summary>
public sealed record OptionNommee(Guid Id, string Nom);

/// <summary>Un stage affiché dans le tableau et le volet de consultation —
/// tous les champs déjà résolus (noms plutôt qu'identifiants nus), le statut
/// et sa mise en forme calculés une fois ici plutôt que dans chaque binding.
///
/// Converti de record positionnel en classe observable le 2026-10-05
/// (RAPPORT.md §47) pour porter <see cref="EstSelectionne"/> — la sélection
/// groupée (Exporter) a besoin d'un état mutable par ligne, impossible sur un
/// record immuable — même conversion que ClasseCarte (§43). Mêmes propriétés
/// publiques qu'avant (même ordre, mêmes types) : aucun site d'appel
/// existant n'a besoin de changer.</summary>
public sealed partial class StageLigne : ObservableObject
{
    public Guid Id { get; }
    public Guid EleveId { get; }
    public Guid ClasseId { get; }
    public Guid AnneeScolaireId { get; }
    public Guid EnseignantTuteurId { get; }
    public string EleveNom { get; }
    public string ClasseNom { get; }
    public string TuteurPedagogiqueNom { get; }
    public string NomEntreprise { get; }
    public string? AdresseEntreprise { get; }
    public string ThemeStage { get; }
    public string NomMaitreStage { get; }
    public string? TelephoneMaitreStage { get; }
    public string? EmailMaitreStage { get; }
    public DateTime DateDebut { get; }
    public DateTime DateFin { get; }
    public decimal? NoteFinale { get; }
    public decimal NoteSur { get; }
    public string? Appreciation { get; }

    /// <summary>Point 9.1 de l'audit (2026-10-19, mécanisme transverse Archiver/Réactiver) —
    /// jusqu'ici un stage archivé disparaissait purement et simplement (EfStageRepository
    /// filtrait "!EstSupprime"), sans aucun moyen de le retrouver pour le réactiver.</summary>
    public bool EstSupprime { get; }

    public bool EstActive => !EstSupprime;
    public bool EstArchive => EstSupprime;

    /// <summary>Case à cocher de la ligne (2026-10-05, barre de sélection
    /// groupée/Exporter) — même idiome que ClasseCarte.EstSelectionne/
    /// EleveLigne.EstSelectionne.</summary>
    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public StageLigne(
        Guid id, Guid eleveId, Guid classeId, Guid anneeScolaireId, Guid enseignantTuteurId,
        string eleveNom, string classeNom, string tuteurPedagogiqueNom,
        string nomEntreprise, string? adresseEntreprise, string themeStage,
        string nomMaitreStage, string? telephoneMaitreStage, string? emailMaitreStage,
        DateTime dateDebut, DateTime dateFin, decimal? noteFinale, decimal noteSur, string? appreciation,
        bool estSupprime = false)
    {
        Id = id;
        EleveId = eleveId;
        ClasseId = classeId;
        AnneeScolaireId = anneeScolaireId;
        EnseignantTuteurId = enseignantTuteurId;
        EleveNom = eleveNom;
        ClasseNom = classeNom;
        TuteurPedagogiqueNom = tuteurPedagogiqueNom;
        NomEntreprise = nomEntreprise;
        AdresseEntreprise = adresseEntreprise;
        ThemeStage = themeStage;
        NomMaitreStage = nomMaitreStage;
        TelephoneMaitreStage = telephoneMaitreStage;
        EmailMaitreStage = emailMaitreStage;
        DateDebut = dateDebut;
        DateFin = dateFin;
        NoteFinale = noteFinale;
        NoteSur = noteSur;
        Appreciation = appreciation;
        EstSupprime = estSupprime;
    }

    public StatutStage Statut =>
        NoteFinale is not null ? StatutStage.Evalue :
        DateTime.Today < DateDebut ? StatutStage.AVenir :
        DateTime.Today > DateFin ? StatutStage.TermineSansNote :
        StatutStage.EnCours;

    public string StatutLibelle => Statut switch
    {
        StatutStage.AVenir => "À venir",
        StatutStage.EnCours => "En cours",
        StatutStage.TermineSansNote => "Terminé — à noter",
        StatutStage.Evalue => "Évalué",
        _ => "—",
    };

    public bool EstAVenir => Statut == StatutStage.AVenir;
    public bool EstEnCours => Statut == StatutStage.EnCours;
    public bool EstTermineSansNote => Statut == StatutStage.TermineSansNote;
    public bool EstEvalue => Statut == StatutStage.Evalue;

    public string Periode => $"{DateDebut:dd/MM/yyyy} – {DateFin:dd/MM/yyyy}";

    public string NoteAffichee => NoteFinale is { } note ? $"{note:0.##}/{NoteSur:0.##}" : "—";
}
