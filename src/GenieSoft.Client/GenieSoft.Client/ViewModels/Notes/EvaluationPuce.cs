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
    }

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
    public void DefinirProgression(int saisies, int effectif) =>
        Progression = effectif == 0 ? string.Empty : $"{saisies}/{effectif} saisie{(saisies > 1 ? "s" : string.Empty)}";

    public bool EstBrouillon => Statut == StatutEvaluationApi.Brouillon;
    public bool EstAValider => Statut == StatutEvaluationApi.Soumise;
    public bool EstVerrouillee => Statut == StatutEvaluationApi.Validee;

    public string EtatLibelle => Statut switch
    {
        StatutEvaluationApi.Validee => "Verrouillée",
        StatutEvaluationApi.Soumise => "À valider",
        _ => "Brouillon",
    };

    public string BaremeAffiche => CalculsNotes.FormaterNote(Bareme);
    public string CoefficientAffiche => CalculsNotes.FormaterNote(Coefficient);

    /// <summary>« sur 20 · coef. 1 ».</summary>
    public string Detail => $"sur {BaremeAffiche} · coef. {CoefficientAffiche}";

    public string DateAffichee => Date.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Description lue par un lecteur d'écran et affichée en info-bulle.</summary>
    public string Description => $"{Nom}, {Detail}, {DateAffichee}, {EtatLibelle}";
}
