using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Une année scolaire dans la liste de la section « Années scolaires ». « En cours » est déduit des DATES du jour : le
/// domaine n'a pas encore de statut d'année (RAPPORT.md §96, Phase 2) et l'ancien libellé « Année scolaire active » désignait en
/// réalité la première ligne d'une liste triée.</summary>
public sealed partial class LigneAnnee : ObservableObject
{
    public LigneAnnee(AnneeScolaireApiDto annee, DateTime aujourdhui)
    {
        Annee = annee;
        var debut = DatesCalendaires.Normaliser(annee.DateDebut);
        var fin = DatesCalendaires.Normaliser(annee.DateFin);
        PlageTexte = $"{ReglesAnneeScolaire.Formater(debut)} – {ReglesAnneeScolaire.Formater(fin)}";
        EstEnCours = debut <= aujourdhui.Date && aujourdhui.Date <= fin;
    }

    public AnneeScolaireApiDto Annee { get; }

    public Guid Id => Annee.Id;

    public string Libelle => Annee.Libelle;

    public string PlageTexte { get; }

    public bool EstEnCours { get; }

    [ObservableProperty]
    public partial bool EstSelectionnee { get; set; }

    // Travail 12b : statut décidé par le serveur ; badge coloré et actions proposées selon lui.
    public string StatutTexte => GenieSoft.Client.Controls.AppShell.TexteStatutAnnee(Annee.Statut);
    public bool EstCloturee => Annee.EstCloturee;
    public bool EstEnPreparation => Annee.Statut == "EnPreparation";
    public bool StatutEnCours => Annee.Statut == "EnCours";
    public bool EstRouverte => Annee.Rouverte;

    /// <summary>Motif obligatoire pour rouvrir une année clôturée (5 à 500 caractères, contrôlé aussi par le serveur).</summary>
    [ObservableProperty]
    public partial string MotifReouverture { get; set; } = string.Empty;

    /// <summary>Travail 24 : mot de passe retapé pour rouvrir (vérifié par le serveur, échec compté comme à la connexion).</summary>
    [ObservableProperty]
    public partial string MotDePasseReouverture { get; set; } = string.Empty;
}

public sealed class LignePeriode
{
    public LignePeriode(PeriodeNotationApiDto periode)
    {
        Periode = periode;
        PlageTexte = $"{ReglesAnneeScolaire.Formater(periode.DateDebut)} – {ReglesAnneeScolaire.Formater(periode.DateFin)}";
    }

    public PeriodeNotationApiDto Periode { get; }

    public Guid Id => Periode.Id;

    public string Nom => Periode.Nom;

    public string PlageTexte { get; }

    public bool EstEnCours => Periode.EnCours;
}

public sealed class LigneNiveau
{
    public LigneNiveau(NiveauClasseApiDto niveau) => Niveau = niveau;

    public NiveauClasseApiDto Niveau { get; }

    public Guid Id => Niveau.Id;

    public string Nom => Niveau.Nom;

    public bool ASonExamen => Niveau.TypeExamenAssocie is not null;

    /// <summary>« BEPC », « Baccalauréat »… ou vide.</summary>
    public string ExamenTexte => Niveau.TypeExamenAssocie is { } examen ? LibellesTypeExamen.Pour(examen) : string.Empty;
}

/// <summary>Un cycle (Jardin d'enfants, Primaire, Collège, Lycée) et ses niveaux : UNE seule liste groupée remplace les cinq blocs
/// copiés-collés de l'ancienne vue.</summary>
public sealed partial class GroupeCycle : ObservableObject
{
    public GroupeCycle(CycleApi cycle, string libelle)
    {
        Cycle = cycle;
        Libelle = libelle;
        Niveaux.CollectionChanged += SurChangementNiveaux;
    }

    public CycleApi Cycle { get; }

    public string Libelle { get; }

    /// <summary>Vrai si le cycle est activé dans l'onglet Identité : seuls les cycles activés acceptent de nouveaux niveaux.</summary>
    [ObservableProperty]
    public partial bool EstActif { get; set; }

    public ObservableCollection<LigneNiveau> Niveaux { get; } = [];

    public bool EstVide => Niveaux.Count == 0;

    public string Resume => Niveaux.Count switch
    {
        0 => "Aucun niveau",
        1 => "1 niveau",
        var n => $"{n} niveaux",
    };

    private void SurChangementNiveaux(object? expediteur, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(EstVide));
        OnPropertyChanged(nameof(Resume));
    }
}

/// <summary>Un cycle proposé dans le formulaire « Nouveau niveau » (uniquement les cycles activés).</summary>
public sealed record OptionCycle(CycleApi Cycle, string Libelle);

public sealed class LigneTypeEvaluation
{
    public LigneTypeEvaluation(TypeEvaluationApiDto type) => Type = type;

    public TypeEvaluationApiDto Type { get; }

    public string Libelle => Type.Libelle;

    public string Code => Type.Code;

    public bool EstSysteme => Type.Systeme;

    public bool EstPersonnalise => !Type.Systeme;

    public string OrigineTexte => Type.Systeme ? "Fourni par GénieSchool" : "Propre à votre établissement";

    /// <summary>« Composition », « Devoir »… ; « À préciser » tant que la catégorie n'est pas choisie (le moteur le traite alors d'après le code).</summary>
    public string CategorieTexte => LibellesBulletin.Categorie(Type.Categorie);
}

public sealed class LigneStatut
{
    public LigneStatut(Guid id, string code, string libelle, bool systeme, bool? compteCommeActif)
    {
        Id = id;
        Code = code;
        Libelle = libelle;
        EstSysteme = systeme;
        CompteCommeActif = compteCommeActif;
    }

    public Guid Id { get; }

    public string Code { get; }

    public string Libelle { get; }

    public bool EstSysteme { get; }

    /// <summary>Null pour un statut d'enseignant (la notion n'existe que pour les élèves).</summary>
    public bool? CompteCommeActif { get; }

    public bool AUnEtatEffectifs => CompteCommeActif is not null;

    public string EtatEffectifsTexte => CompteCommeActif switch
    {
        true => "Dans les effectifs",
        false => "Hors effectifs",
        _ => string.Empty,
    };

    public string OrigineTexte => EstSysteme ? "Fourni par GénieSchool" : "Propre à votre établissement";
}

public sealed class LigneFiliere
{
    public LigneFiliere(FiliereApiDto filiere, string typeNom)
    {
        Filiere = filiere;
        TypeNom = typeNom;
    }

    public FiliereApiDto Filiere { get; }

    public Guid Id => Filiere.Id;

    public string Nom => Filiere.Nom;

    public string TypeNom { get; }
}
