using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Ce que l'utilisateur choisit quand il change d'évaluation avec des notes saisies mais pas enregistrées.</summary>
public enum ChoixModifications
{
    Rester,
    Enregistrer,
    Abandonner,
}

/// <summary>Modale « Modifications non enregistrées » (RAPPORT.md §110, lot 1A) : trois issues claires — enregistrer, abandonner, ou rester pour continuer la saisie. Avant, changer d'évaluation, de classe, de
/// matière ou de période reconstruisait la grille et PERDAIT les saisies en silence. (Quitter l'écran passe par la garde générale <c>GardeChangementsNonEnregistres</c>.)</summary>
public sealed partial class ModificationsNonEnregistreesViewModel : ModalViewModelBase<ChoixModifications>
{
    public ModificationsNonEnregistreesViewModel(int nombreModifications, string nomEvaluation)
    {
        Message = nombreModifications == 1
            ? $"1 note de « {nomEvaluation} » n'est pas enregistrée. Que voulez-vous faire ?"
            : $"{nombreModifications} notes de « {nomEvaluation} » ne sont pas enregistrées. Que voulez-vous faire ?";
    }

    public string Titre => "Modifications non enregistrées";

    public string Message { get; }

    [RelayCommand]
    private void Enregistrer() => Fermer(ChoixModifications.Enregistrer);

    [RelayCommand]
    private void Abandonner() => Fermer(ChoixModifications.Abandonner);

    [RelayCommand]
    private void Rester() => Fermer(ChoixModifications.Rester);
}
