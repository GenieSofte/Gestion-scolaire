using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Une case de la matrice des tarifs (RAPPORT.md §100, Phase 1) : le montant d'un type de frais pour un niveau de classe, sur la période affichée.
/// Elle porte ses propres commandes (commencer, valider, annuler, retirer) : la même vue de case sert à la matrice et à la liste de cartes de l'écran
/// étroit, sans dépendre de l'écran qui l'héberge. L'édition se fait EN LIGNE : un clic, le montant, Entrée pour enregistrer, Échap pour annuler.</summary>
public sealed partial class CelluleTarif : ObservableObject
{
    private readonly Action<CelluleTarif> _commencer;
    private readonly Func<CelluleTarif, Task> _valider;
    private readonly Action<CelluleTarif> _annuler;
    private readonly Func<CelluleTarif, Task> _retirer;

    public CelluleTarif(
        NiveauClasseApiDto niveau, TypeFraisApiDto type, GrilleTarifaireApiDto? grille, bool peutEcrire, bool peutRetirer,
        Action<CelluleTarif> commencer, Func<CelluleTarif, Task> valider, Action<CelluleTarif> annuler, Func<CelluleTarif, Task> retirer)
    {
        NiveauId = niveau.Id;
        NiveauNom = niveau.Nom;
        TypeId = type.Id;
        TypeNom = type.Nom;
        GrilleId = grille?.Id;
        Montant = grille?.Montant;
        PeutEcrire = peutEcrire;
        PeutRetirer = peutRetirer && grille is not null;

        _commencer = commencer;
        _valider = valider;
        _annuler = annuler;
        _retirer = retirer;

        CommencerCommand = new RelayCommand(() => _commencer(this), () => PeutEcrire);
        ValiderCommand = new AsyncRelayCommand(() => _valider(this));
        AnnulerCommand = new RelayCommand(() => _annuler(this));
        RetirerCommand = new AsyncRelayCommand(() => _retirer(this), () => PeutRetirer);
    }

    public Guid NiveauId { get; }

    public string NiveauNom { get; }

    public Guid TypeId { get; }

    public string TypeNom { get; }

    /// <summary>Identifiant du tarif existant, ou null si ce niveau n'a pas encore de tarif pour ce type.</summary>
    public Guid? GrilleId { get; }

    public decimal? Montant { get; }

    public bool ADesTarif => Montant is not null;

    /// <summary>Vrai si l'utilisateur a le droit de définir (case vide) ou de modifier (case remplie) ce tarif.</summary>
    public bool PeutEcrire { get; }

    public bool PeutRetirer { get; }

    /// <summary>Finances, Travail 2b : une case vide affiche « + », jamais un tiret ni un 0 (un niveau sans montant n'est jamais facturé).</summary>
    public string MontantTexte => Montant is { } m ? MontantsFcfa.Formater(m) : "+";

    public string ActionTexte => ADesTarif ? "Modifier" : "Ajouter";

    public string NomAccessible => $"{NiveauNom}, {TypeNom} : {(ADesTarif ? MontantTexte : "aucun tarif")}. {ActionTexte} le tarif.";

    public string NomAccessibleRetrait => $"Retirer le tarif de {NiveauNom} pour {TypeNom}";

    [ObservableProperty]
    public partial bool EstEnEdition { get; set; }

    /// <summary>Le montant en cours de saisie (chiffres, avec ou sans espaces).</summary>
    [ObservableProperty]
    public partial string Brouillon { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Erreur { get; set; }

    [ObservableProperty]
    public partial string? Avertissement { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    public ICommand CommencerCommand { get; }

    public ICommand ValiderCommand { get; }

    public ICommand AnnulerCommand { get; }

    public ICommand RetirerCommand { get; }

    internal void OuvrirEdition()
    {
        Brouillon = Montant is { } m ? decimal.Truncate(m).ToString("0", CultureInfo.InvariantCulture) : string.Empty;
        Erreur = null;
        Avertissement = null;
        EstEnEdition = true;
    }

    internal void FermerEdition()
    {
        EstEnEdition = false;
        Erreur = null;
        Avertissement = null;
    }

    partial void OnBrouillonChanged(string value)
    {
        Erreur = null;
        Avertissement = MontantsFcfa.TryAnalyser(value, out var montant)
            ? ReglesTarif.ValiderMontant(montant).Avertissement(ReglesTarif.ChampMontant)
            : null;
    }
}

/// <summary>Une ligne de la matrice : un niveau de classe et ses cases (une par type de frais, dans l'ordre des colonnes).</summary>
public sealed class LigneNiveauTarifs
{
    public LigneNiveauTarifs(NiveauClasseApiDto niveau, string cycleTexte, IReadOnlyList<CelluleTarif> cellules, bool peutCopier, Func<LigneNiveauTarifs, Task> copier)
    {
        Niveau = niveau;
        CycleTexte = cycleTexte;
        Cellules = cellules;
        CopierCommand = new AsyncRelayCommand(() => copier(this), () => peutCopier);
    }

    public NiveauClasseApiDto Niveau { get; }

    public Guid NiveauId => Niveau.Id;

    public string NiveauNom => Niveau.Nom;

    public string CycleTexte { get; }

    public IReadOnlyList<CelluleTarif> Cellules { get; }

    public int NombreAvecTarif => Cellules.Count(c => c.ADesTarif);

    public int NombreSansTarif => Cellules.Count - NombreAvecTarif;

    public bool ATousLesTarifs => NombreSansTarif == 0;

    /// <summary>« Complet » ou « 2 sans tarif » : l'état du niveau d'un coup d'œil.</summary>
    public string ResumeTexte => ATousLesTarifs ? "Complet" : $"{NombreSansTarif} sans tarif";

    public ICommand CopierCommand { get; }
}

/// <summary>Une colonne de la matrice : un type de frais, avec l'action « Appliquer à tous les niveaux ».</summary>
public sealed class ColonneTarif
{
    public ColonneTarif(TypeFraisApiDto type, bool peutAppliquer, Func<ColonneTarif, Task> appliquer)
    {
        Type = type;
        AppliquerATousCommand = new AsyncRelayCommand(() => appliquer(this), () => peutAppliquer);
    }

    public TypeFraisApiDto Type { get; }

    public string Nom => Type.Nom;

    public ICommand AppliquerATousCommand { get; }
}

/// <summary>Un ancien tarif à vérifier (RAPPORT.md §100, Phase 1) : une grille qui ne figure pas dans la matrice parce qu'elle n'a pas de niveau (l'ancienne grille
/// « tous niveaux »), ou parce qu'elle ne s'appliquerait à aucune classe (secteur différent de l'établissement, type d'enseignement non activé), ou parce que
/// son type ou sa période est archivé. Elle reste lisible, convertible quand c'est possible, et retirable.</summary>
public sealed class LigneAncienTarif
{
    public LigneAncienTarif(
        GrilleTarifaireApiDto grille, IReadOnlyList<string> raisons, string? motifConversionImpossible, bool peutConvertir, bool peutRetirer,
        Func<LigneAncienTarif, Task> convertir, Func<LigneAncienTarif, Task> retirer)
    {
        Grille = grille;
        Raisons = raisons;
        MotifConversionImpossible = motifConversionImpossible;
        PeutConvertir = peutConvertir && motifConversionImpossible is null;
        PeutRetirer = peutRetirer;

        ConvertirCommand = new AsyncRelayCommand(() => convertir(this), () => PeutConvertir);
        RetirerCommand = new AsyncRelayCommand(() => retirer(this), () => PeutRetirer);
    }

    public GrilleTarifaireApiDto Grille { get; }

    public IReadOnlyList<string> Raisons { get; }

    /// <summary>Pourquoi la conversion est impossible (type archivé, type d'enseignement non activé…), ou null si elle est possible.</summary>
    public string? MotifConversionImpossible { get; }

    public bool PeutConvertir { get; }

    public bool PeutRetirer { get; }

    public string Titre => $"{Grille.TypeFraisNom} — {Grille.PeriodeFraisLibelle}";

    public string Detail =>
        $"{MontantsFcfa.Formater(Grille.Montant)} · {Grille.NiveauClasseNom ?? "Tous les niveaux"} · " +
        $"{(Grille.Secteur == SecteurApi.Public ? "Secteur public" : "Secteur privé")} · " +
        $"{(Grille.TypeEnseignement == TypeEnseignementApi.General ? "Général" : "Professionnel")}";

    public string RaisonsTexte => string.Join(" · ", Raisons);

    public ICommand ConvertirCommand { get; }

    public ICommand RetirerCommand { get; }
}
