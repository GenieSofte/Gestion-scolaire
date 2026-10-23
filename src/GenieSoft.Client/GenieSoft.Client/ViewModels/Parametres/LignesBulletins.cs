using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Bulletins;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Un modèle de bulletin dans la liste de Paramètres › Académique › Bulletins (RAPPORT.md §119) : sa version en service
/// (la dernière non archivée de sa famille).</summary>
public sealed class LigneModeleBulletin
{
    public LigneModeleBulletin(GabaritBulletinApiDto modele, bool parDefautEffectif)
    {
        Modele = modele;
        EstParDefaut = parDefautEffectif;
    }

    public GabaritBulletinApiDto Modele { get; }

    public Guid Id => Modele.Id;

    public string Nom => Modele.Nom;

    public bool EstSysteme => Modele.Systeme;

    public bool EstPersonnalise => !Modele.Systeme;

    /// <summary>Le modèle que les niveaux sans modèle propre utilisent.</summary>
    public bool EstParDefaut { get; }

    public string OrigineTexte => Modele.Systeme ? "Fourni par GénieSchool" : "Propre à votre établissement";

    public string VersionTexte => $"Version {Modele.Version}";

    public string DispositionTexte => Modele.DefinitionTypee?.Presentation.Disposition == DispositionBulletin.Professionnelle
        ? "Mise en page « Formation professionnelle »"
        : "Mise en page « Collège / lycée »";

    /// <summary>Faux si la définition du modèle est illisible : il reste listé, mais ne se duplique ni ne se modifie.</summary>
    public bool EstUtilisable => Modele.DefinitionTypee is not null;

    public string ResumeCalcul
    {
        get
        {
            if (Modele.DefinitionTypee is not { } definition)
            {
                return "Définition illisible sur ce poste";
            }

            var composantes = string.Join(" + ", definition.Calcul.Composantes.Select(c => c.Libelle.ToLowerInvariant()));
            var rangs = definition.Calcul.RangGeneral ? "avec rang" : "sans rang";
            return $"Moyenne de matière : {composantes} · {rangs}";
        }
    }
}

/// <summary>Un choix du menu « Modèle de ce niveau » : un modèle (par sa famille) ou « Modèle par défaut de l'école » (famille nulle).</summary>
public sealed record ChoixModeleNiveau(Guid? Famille, string Libelle)
{
    public override string ToString() => Libelle;
}

/// <summary>Un niveau et son choix de modèle de bulletin.</summary>
public sealed partial class LigneNiveauModele : ObservableObject
{
    public LigneNiveauModele(NiveauClasseApiDto niveau, ObservableCollection<ChoixModeleNiveau> choix, ChoixModeleNiveau selection)
    {
        Niveau = niveau;
        Choix = choix;
        Selection = selection;
    }

    public NiveauClasseApiDto Niveau { get; }

    public string Nom => Niveau.Nom;

    public ObservableCollection<ChoixModeleNiveau> Choix { get; }

    [ObservableProperty]
    public partial ChoixModeleNiveau Selection { get; set; }
}
