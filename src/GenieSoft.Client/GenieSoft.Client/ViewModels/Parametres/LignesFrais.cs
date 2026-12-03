using System;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Une ligne de la liste des types de frais (RAPPORT.md §100, Phase 1) : le type, ce qui s'y rattache, et le verbe juste de l'action de
/// retrait — « Supprimer » pour un type qui n'a jamais servi, « Archiver » pour un type utilisé.</summary>
public sealed class LigneTypeFrais
{
    public LigneTypeFrais(TypeFraisApiDto type, DependantsFrais usage)
    {
        Type = type;
        Usage = usage;
    }

    public TypeFraisApiDto Type { get; }

    public DependantsFrais Usage { get; }

    public Guid Id => Type.Id;

    public string Nom => Type.Nom;

    public bool EstSysteme => Type.Systeme;

    public bool EstArchive => Type.EstArchive;

    /// <summary>Seuls les types propres à l'établissement, et non archivés, se renomment ou se retirent.</summary>
    public bool PeutEtreModifie => !Type.Systeme && !Type.EstArchive;

    public string OrigineTexte => Type.Systeme ? "Fourni par GénieSchool" : "Propre à votre établissement";

    public string UsageTexte => Usage.UsageCourt;

    public string RecurrenceTexte => Type.Recurrent ? "Payé à chaque période" : "Payé une seule fois par an";

    public string ChangerRecurrenceTexte => Type.Recurrent ? "Payer une seule fois par an" : "Payer à chaque période";

    public string RetraitTexte => Usage.EstInutilise ? "Supprimer" : "Archiver";

    /// <summary>Finances, Travail 2c : la catégorie, en couleur doublée d'une icône et d'un mot (bleu + cadenas obligatoire, violet + crayon facultatif).</summary>
    public bool EstObligatoire => Type.Obligatoire;

    public bool EstFacultatif => !Type.Obligatoire;

    public string CategorieTexte => Type.Obligatoire ? "Obligatoire" : "Facultatif";

    public string ChangerCategorieTexte => Type.Obligatoire ? "Rendre facultatif" : "Rendre obligatoire";
}

/// <summary>Une ligne de la liste des périodes de frais — même rôle que <see cref="LigneTypeFrais"/>.</summary>
public sealed class LignePeriodeFrais
{
    public LignePeriodeFrais(PeriodeFraisApiDto periode, DependantsFrais usage)
    {
        Periode = periode;
        Usage = usage;
    }

    public PeriodeFraisApiDto Periode { get; }

    public DependantsFrais Usage { get; }

    public Guid Id => Periode.Id;

    public string Libelle => Periode.Libelle;

    public bool EstSysteme => Periode.Systeme;

    public bool EstArchive => Periode.EstArchive;

    public bool PeutEtreModifiee => !Periode.Systeme && !Periode.EstArchive;

    public string OrigineTexte => Periode.Systeme ? "Fournie par GénieSchool" : "Propre à votre établissement";

    public string UsageTexte => Usage.UsageCourt;

    public string RetraitTexte => Usage.EstInutilise ? "Supprimer" : "Archiver";
}
