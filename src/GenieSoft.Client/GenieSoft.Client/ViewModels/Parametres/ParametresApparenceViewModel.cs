using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Configuration;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Onglet « Apparence » de Paramètres, extrait de ParametresViewModel
/// (découpage du 2026-09-28) : sélecteur de thème. Aucune dépendance à un
/// repository — contenu déplacé tel quel, aucun comportement changé, voir
/// RAPPORT.md pour l'historique de conception.
/// </summary>
public partial class ParametresApparenceViewModel : ViewModelBase
{
    /// <summary>Sélecteur de thème — réellement fonctionnel depuis le
    /// 2026-09-21 (recommandation UX/UI validée) : applique
    /// Application.Current.RequestedThemeVariant ET persiste le choix dans
    /// "preferences.json" (voir PreferencesLocales/App.axaml.cs), pour que le
    /// thème choisi survive au redémarrage — contrairement à
    /// client.settings.json (ConfigurationClient), qui porte des réglages
    /// "fixés une fois à l'installation", pas une préférence modifiable
    /// librement comme celle-ci.</summary>
    [ObservableProperty]
    public partial string ThemeSelectionne { get; set; } = PreferencesLocales.Charger().Theme;

    public bool ThemeEstClair => ThemeSelectionne == "light";
    public bool ThemeEstSombre => ThemeSelectionne == "dark";
    public bool ThemeEstSysteme => ThemeSelectionne == "system";

    partial void OnThemeSelectionneChanged(string value)
    {
        OnPropertyChanged(nameof(ThemeEstClair));
        OnPropertyChanged(nameof(ThemeEstSombre));
        OnPropertyChanged(nameof(ThemeEstSysteme));

        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = value switch
            {
                "light" => ThemeVariant.Light,
                "dark" => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
        }

        new PreferencesLocales(value).Enregistrer();
    }

    [RelayCommand]
    private void SelectionnerThemeClair() => ThemeSelectionne = "light";

    [RelayCommand]
    private void SelectionnerThemeSombre() => ThemeSelectionne = "dark";

    [RelayCommand]
    private void SelectionnerThemeSysteme() => ThemeSelectionne = "system";
}
