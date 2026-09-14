using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>
/// Alimente PremiereConnexionView (premiere-connexion.html) : changement de
/// mot de passe obligatoire à la première connexion. Même validation que
/// premiere-connexion.html:101-112 (vide / ne correspond pas), sans la
/// navigation vers tableau-de-bord.html qui suit (écran pas encore construit).
/// </summary>
public partial class PremiereConnexionViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string NouveauMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool NouveauMotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial string? NouveauMotDePasseErreur { get; set; }

    [ObservableProperty]
    public partial string ConfirmerMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool ConfirmerMotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial string? ConfirmerMotDePasseErreur { get; set; }

    [RelayCommand]
    private void BasculerVisibiliteNouveauMotDePasse() => NouveauMotDePasseVisible = !NouveauMotDePasseVisible;

    [RelayCommand]
    private void BasculerVisibiliteConfirmerMotDePasse() => ConfirmerMotDePasseVisible = !ConfirmerMotDePasseVisible;

    [RelayCommand]
    private void DefinirMotDePasse()
    {
        var vide = string.IsNullOrWhiteSpace(NouveauMotDePasse);
        var neCorrespondPas = !vide && NouveauMotDePasse != ConfirmerMotDePasse;

        NouveauMotDePasseErreur = vide ? "Saisissez un nouveau mot de passe." : null;
        ConfirmerMotDePasseErreur = neCorrespondPas ? "Les mots de passe ne correspondent pas." : null;
    }
}
