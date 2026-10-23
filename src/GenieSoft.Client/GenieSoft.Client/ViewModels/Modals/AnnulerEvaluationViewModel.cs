using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Annuler l'évaluation » (RAPPORT.md §120) : le motif est obligatoire. L'évaluation et ses notes restent visibles, barrées,
/// mais ne comptent plus dans aucune moyenne. Ferme avec le motif, ou null si l'utilisateur renonce.</summary>
public sealed partial class AnnulerEvaluationViewModel : ModalViewModelBase<string?>
{
    public AnnulerEvaluationViewModel(string nomEvaluation)
    {
        Description = $"« {nomEvaluation} » restera visible avec ses notes, mais ne comptera plus dans aucune moyenne. Vous pourrez la rétablir.";
    }

    public string Description { get; }

    [ObservableProperty]
    public partial string Motif { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MotifErreur { get; set; }

    partial void OnMotifChanged(string value) => MotifErreur = null;

    [RelayCommand]
    private void Confirmer()
    {
        var resultat = ReglesEvaluation.ValiderMotifAnnulation(Motif);
        MotifErreur = resultat.Erreur(ReglesEvaluation.ChampMotif);
        if (resultat.EstValide)
        {
            Fermer(TexteNormalise.Nettoyer(Motif));
        }
    }

    [RelayCommand]
    private void Annuler() => Fermer(null);
}
