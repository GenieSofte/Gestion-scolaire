using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>
/// Alimente MotDePasseOublieView (mot-de-passe-oublie.html) : un assistant à
/// deux étapes, identifiant puis code + nouveau mot de passe, dont
/// EtapeReset pilote laquelle des deux est visible — traduction de
/// stepIdentifiant.hidden / stepReset.hidden (mot-de-passe-oublie.html:168-169).
///
/// Écart assumé sur EnvoyerCode : le JS d'origine (mot-de-passe-oublie.html:167)
/// personnalise le sous-titre avec l'identifiant masqué (maskIdentifiant).
/// Cet écran garde un texte fixe, comme demandé — la personnalisation n'est
/// pas une interaction, seulement une donnée de démonstration.
/// </summary>
public partial class MotDePasseOublieViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial bool EtapeReset { get; set; }

    [ObservableProperty]
    public partial string Identifiant { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? IdentifiantErreur { get; set; }

    [ObservableProperty]
    public partial string Code { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? CodeErreur { get; set; }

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

    /// <summary>mot-de-passe-oublie.html:160-171 : n'avance à l'étape 2 que si
    /// l'identifiant n'est pas vide.</summary>
    [RelayCommand]
    private void EnvoyerCode()
    {
        var vide = string.IsNullOrWhiteSpace(Identifiant);
        IdentifiantErreur = vide ? "Saisissez votre email ou votre téléphone enregistré." : null;
        if (vide) return;

        EtapeReset = true;
    }

    /// <summary>mot-de-passe-oublie.html:173-175 : ne fait, dans la maquette,
    /// qu'afficher un toast de confirmation — ce projet n'a pas encore de
    /// composant toast (hors périmètre de ce lot d'écrans), donc rien à
    /// reproduire ici sans l'inventer.</summary>
    [RelayCommand]
    private void RenvoyerCode()
    {
    }

    /// <summary>mot-de-passe-oublie.html:177-193 : code et nouveau mot de
    /// passe obligatoires, confirmation qui doit correspondre.</summary>
    [RelayCommand]
    private void ReinitialiserMotDePasse()
    {
        var codeVide = string.IsNullOrWhiteSpace(Code);
        var motDePasseVide = string.IsNullOrWhiteSpace(NouveauMotDePasse);
        var neCorrespondPas = !motDePasseVide && NouveauMotDePasse != ConfirmerMotDePasse;

        CodeErreur = codeVide ? "Saisissez le code reçu." : null;
        NouveauMotDePasseErreur = motDePasseVide ? "Saisissez un nouveau mot de passe." : null;
        ConfirmerMotDePasseErreur = neCorrespondPas ? "Les mots de passe ne correspondent pas." : null;
    }
}
