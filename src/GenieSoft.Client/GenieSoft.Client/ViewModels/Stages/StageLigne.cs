using System;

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
/// et sa mise en forme calculés une fois ici plutôt que dans chaque binding.</summary>
public sealed record StageLigne(
    Guid Id, Guid EleveId, Guid ClasseId, Guid AnneeScolaireId, Guid EnseignantTuteurId,
    string EleveNom, string ClasseNom, string TuteurPedagogiqueNom,
    string NomEntreprise, string? AdresseEntreprise, string ThemeStage,
    string NomMaitreStage, string? TelephoneMaitreStage, string? EmailMaitreStage,
    DateTime DateDebut, DateTime DateFin, decimal? NoteFinale, decimal NoteSur, string? Appreciation)
{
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
