using System;
using System.Collections.Generic;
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

    /// <summary>Enseignants proposables pour cette matière : les enseignants actifs, plus l'enseignant
    /// déjà affecté même s'il est devenu inactif — sans lui, l'affectation existante disparaîtrait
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

    partial void OnEstCocheeChanged(bool value) => Erreur = null;

    partial void OnEnseignantChanged(EnseignantApiDto? value) => Erreur = null;

    internal void DefinirOrigine(AffectationEnseignantApiDto? origine) => Origine = origine;
}
