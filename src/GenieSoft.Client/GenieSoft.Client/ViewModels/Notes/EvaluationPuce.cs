using System;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>Une évaluation du contexte Classe / Matière / Période, présentée sous forme de puce sélectionnable (RAPPORT.md §110, lot 1B). Remplace la colonne du tableau « une colonne par évaluation » : on saisit
/// une évaluation à la fois. L'ÉTAT est dit en mots (« Brouillon », « À valider », « Verrouillée ») et jamais par un seul pictogramme : l'ancien cadenas servait à la fois de bouton et d'état.</summary>
public sealed partial class EvaluationPuce : ObservableObject
{
    public EvaluationPuce(EvaluationApiDto evaluation)
    {
        Id = evaluation.Id;
        Nom = evaluation.Nom;
        Bareme = evaluation.NoteMaximale ?? 20m;
        Coefficient = evaluation.Coefficient ?? 1m;
        Date = evaluation.DateEvaluation;
        Statut = evaluation.Statut;
        TypeEvaluationId = evaluation.TypeEvaluationId;
        EstAnnulee = evaluation.Annulee;
        MotifAnnulation = evaluation.MotifAnnulation;
    }

    /// <summary>Évaluation annulée (RAPPORT.md §120) : elle reste visible, mais ni elle ni ses notes ne comptent plus.</summary>
    public bool EstAnnulee { get; }

    public string? MotifAnnulation { get; }

    /// <summary>Type de l'évaluation : affiché (non modifiable) dans la modale « Modifier l'évaluation ».</summary>
    public Guid TypeEvaluationId { get; }

    public Guid Id { get; }
    public string Nom { get; }

    /// <summary>Barème (note maximale) ; 20 par défaut, comme dans le calcul des moyennes.</summary>
    public decimal Bareme { get; }

    public decimal Coefficient { get; }
    public DateTime Date { get; }
    public StatutEvaluationApi Statut { get; }

    [ObservableProperty]
    public partial bool EstSelectionnee { get; set; }

    /// <summary>« 24/28 notés » : où en est la saisie de cette évaluation, sans l'ouvrir (RAPPORT.md §114, S6).</summary>
    [ObservableProperty]
    public partial string Progression { get; set; } = string.Empty;

    /// <summary>Met à jour la progression : élèves notés ou absents sur l'effectif.</summary>
    public void DefinirProgression(int saisies, int effectif)
    {
        Progression = effectif == 0 ? string.Empty : $"{saisies}/{effectif} saisie{(saisies > 1 ? "s" : string.Empty)}";
        PartSaisie = effectif == 0 ? 0 : (double)saisies / effectif;
    }

    /// <summary>Travail 22d : la barre de 2 px sous la puce (part des élèves notés ou absents).</summary>
    [ObservableProperty]
    public partial double PartSaisie { get; set; }

    public bool EstBrouillon => Statut == StatutEvaluationApi.Brouillon;
    public bool EstAValider => Statut == StatutEvaluationApi.Soumise;
    public bool EstVerrouillee => Statut == StatutEvaluationApi.Validee;

    public string EtatLibelle => EstAnnulee
        ? "Annulée"
        : Statut switch
        {
            StatutEvaluationApi.Validee => "Verrouillée",
            StatutEvaluationApi.Soumise => "À valider",
            _ => "Brouillon",
        };

    // Couleur de l'étiquette d'état : une évaluation annulée est en rouge, quel que soit son statut.
    public bool EtiquetteNeutre => EstBrouillon && !EstAnnulee;
    public bool EtiquetteAttention => EstAValider && !EstAnnulee;
    public bool EtiquetteSucces => EstVerrouillee && !EstAnnulee;

    public string BaremeAffiche => CalculsNotes.FormaterNote(Bareme);
    public string CoefficientAffiche => CalculsNotes.FormaterNote(Coefficient);

    /// <summary>« sur 20 · poids 1 ».</summary>
    public string Detail => $"sur {BaremeAffiche} · poids {CoefficientAffiche}";

    /// <summary>En-tête de colonne de la vue d'ensemble (Travail 21a) : « /20 · ×2 ».</summary>
    public string EnteteColonne => $"/{BaremeAffiche} · ×{CoefficientAffiche}";

    public string DateCourte => Date.ToString("dd/MM", System.Globalization.CultureInfo.InvariantCulture);

    public string DateAffichee => Date.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Description lue par un lecteur d'écran et affichée en info-bulle.</summary>
    public string Description => EstAnnulee && !string.IsNullOrWhiteSpace(MotifAnnulation)
        ? $"{Nom}, {Detail}, {DateAffichee}, {EtatLibelle} : {MotifAnnulation}"
        : $"{Nom}, {Detail}, {DateAffichee}, {EtatLibelle}";
}
