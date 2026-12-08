using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// Une ligne de « Matières enseignées » (Points 7.2 et 7.3 de l'audit) : une matière que l'on
/// coche, et l'enseignant qui l'assure dans la classe. <see cref="Origine"/> est l'affectation
/// qui existait à l'ouverture (null pour une nouvelle classe) : c'est par comparaison avec elle
/// que <see cref="SelectionMatieresEnseignees.AppliquerAsync"/> sait quoi créer, retirer ou laisser.
/// </summary>
public sealed partial class LigneMatiereEnseignee : ObservableObject
{
    public MatiereApiDto Matiere { get; }

    /// <summary>Enseignants proposables pour cette matière (Travail 23) : les enseignants actifs qui l'ont dans leur fiche, plus l'enseignant
    /// déjà affecté même s'il est devenu inactif ou n'a plus la matière — sans lui, l'affectation existante disparaîtrait
    /// de l'écran puis du dossier à l'enregistrement.</summary>
    public IReadOnlyList<EnseignantApiDto> Enseignants { get; }

    /// <summary>Affectation en place pour cette matière (null s'il n'y en a pas). Mise à jour à mesure
    /// que les opérations réussissent, pour qu'un nouvel essai après un échec ne refasse que le reste.</summary>
    public AffectationEnseignantApiDto? Origine { get; private set; }

    /// <summary>Coefficient et heures de l'affectation d'origine, reportés sur celle qui la remplace.</summary>
    public decimal? Coefficient { get; }
    public decimal? HeuresParSemaine { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstComplete))]
    public partial bool EstCochee { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstComplete))]
    [NotifyPropertyChangedFor(nameof(LibelleTitulaire))]
    public partial EnseignantApiDto? Enseignant { get; set; }

    /// <summary>Message affiché sous la ligne quand elle est cochée sans enseignant.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? Erreur { get; set; }

    public bool AErreur => !string.IsNullOrEmpty(Erreur);

    /// <summary>Travail 23 : aucun enseignant n'a cette matière dans sa fiche ; dit quoi faire au lieu d'une liste vide.</summary>
    public string? MessageAucunEnseignant => Enseignants.Count == 0
        ? $"Aucun enseignant n'enseigne « {Matiere.Nom} ». Ajoutez la matière dans la fiche d'un enseignant (Enseignants)."
        : null;

    public bool AucunEnseignantVisible => EstCochee && Enseignants.Count == 0;

    /// <summary>L'enseignant gardé d'une ancienne affectation qui n'a plus la matière dans sa fiche : signalé, jamais retiré en silence.</summary>
    public string? AvertissementEnseignant => Enseignant is { } e && !e.MatiereIds.Contains(Matiere.Id)
        ? $"{e.Prenom} {e.Nom} n'a plus « {Matiere.Nom} » dans sa fiche enseignant."
        : null;

    public bool AAvertissementEnseignant => AvertissementEnseignant is not null;

    /// <summary>Cochée et dotée d'un enseignant : seule une ligne complète produit une affectation
    /// et peut être choisie comme titulaire.</summary>
    public bool EstComplete => EstCochee && Enseignant is not null;

    /// <summary>« Mathématiques — Halima Issoufou », tel qu'affiché dans la liste des titulaires.</summary>
    public string LibelleTitulaire => Enseignant is null
        ? Matiere.Nom
        : $"{Matiere.Nom} — {Enseignant.Prenom} {Enseignant.Nom}";

    public LigneMatiereEnseignee(
        MatiereApiDto matiere, IReadOnlyList<EnseignantApiDto> enseignants, AffectationEnseignantApiDto? origine)
    {
        Matiere = matiere;
        Enseignants = enseignants;
        Origine = origine;
        Coefficient = origine?.Coefficient;
        HeuresParSemaine = origine?.HeuresParSemaine;
    }

    partial void OnEstCocheeChanged(bool value)
    {
        Erreur = null;
        // Une seule personne possible : elle est choisie d'office.
        if (value && Enseignant is null && Enseignants.Count == 1) Enseignant = Enseignants[0];
        OnPropertyChanged(nameof(AucunEnseignantVisible));
    }

    partial void OnEnseignantChanged(EnseignantApiDto? value)
    {
        Erreur = null;
        OnPropertyChanged(nameof(AvertissementEnseignant));
        OnPropertyChanged(nameof(AAvertissementEnseignant));
    }

    internal void DefinirOrigine(AffectationEnseignantApiDto? origine) => Origine = origine;
}
