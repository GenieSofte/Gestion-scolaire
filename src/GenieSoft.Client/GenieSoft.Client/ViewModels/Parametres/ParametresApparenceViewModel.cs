using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Onglet « Apparence » de Paramètres, extrait de ParametresViewModel
/// (découpage du 2026-09-28) : sélecteur de thème. Depuis RAPPORT.md
/// (badge du pied de sidebar), la logique d'application/persistance a été
/// déplacée vers <see cref="ServiceTheme"/> — partagée avec la bascule
/// rapide du pied de sidebar — ce ViewModel n'en reste qu'un affichage
/// complet (3 options au lieu de la bascule binaire du badge).
/// </summary>
public partial class ParametresApparenceViewModel : ViewModelBase
{
    /// <summary>Sélecteur de thème — réellement fonctionnel depuis le
    /// 2026-09-21 (recommandation UX/UI validée), désormais appliqué/persisté
    /// via <see cref="ServiceTheme.Definir"/> plutôt qu'ici directement.
    /// Valeur initiale lue une seule fois à la construction : un changement
    /// fait entretemps par le badge du pied de sidebar (même écran, visible
    /// simultanément) ne se reflète qu'à la prochaine ouverture de cet
    /// onglet — compromis assumé plutôt que d'introduire ici le tout premier
    /// abonnement d'un ViewModel à un événement statique partagé de ce
    /// projet (aucun mécanisme de désabonnement/Dispose ViewModel n'existe
    /// encore ailleurs, voir RAPPORT.md).</summary>
    [ObservableProperty]
    public partial string ThemeSelectionne { get; set; } = ServiceTheme.ThemeSelectionne;

    public bool ThemeEstClair => ThemeSelectionne == "light";
    public bool ThemeEstSombre => ThemeSelectionne == "dark";
    public bool ThemeEstSysteme => ThemeSelectionne == "system";

    partial void OnThemeSelectionneChanged(string value)
    {
        OnPropertyChanged(nameof(ThemeEstClair));
        OnPropertyChanged(nameof(ThemeEstSombre));
        OnPropertyChanged(nameof(ThemeEstSysteme));

        ServiceTheme.Definir(value);
    }

    [RelayCommand]
    private void SelectionnerThemeClair() => ThemeSelectionne = "light";

    [RelayCommand]
    private void SelectionnerThemeSombre() => ThemeSelectionne = "dark";

    [RelayCommand]
    private void SelectionnerThemeSysteme() => ThemeSelectionne = "system";

    // ---------- Travail 9b : couleur de la barre latérale ----------

    public IReadOnlyList<OptionBarreLaterale> OptionsBarre { get; } =
        PaletteBarreLaterale.Toutes.Select(p => new OptionBarreLaterale(p, p.Cle == PaletteBarreLaterale.Selectionnee)).ToList();

    [ObservableProperty]
    public partial string? MessageBarre { get; set; }

    [ObservableProperty]
    public partial bool MessageBarreEstErreur { get; set; }

    [RelayCommand]
    private void ChoisirBarre(OptionBarreLaterale? option)
    {
        if (option is null) return;
        var enregistre = PaletteBarreLaterale.Definir(option.Palette.Cle);
        foreach (var o in OptionsBarre) o.EstSelectionnee = o == option;
        MessageBarreEstErreur = !enregistre;
        MessageBarre = enregistre
            ? $"Couleur {option.Palette.Nom} appliquée à tout le logiciel et enregistrée pour cet appareil."
            : $"Couleur {option.Palette.Nom} appliquée pour cette session, mais le choix n'a pas pu être enregistré sur cet appareil. Il faudra le refaire au prochain démarrage.";
    }
}

/// <summary>Une vignette du choix de couleur de la barre latérale.</summary>
public sealed partial class OptionBarreLaterale(PaletteBarre palette, bool estSelectionnee) : ObservableObject
{
    public PaletteBarre Palette { get; } = palette;
    public string Recommande => Palette.Cle == PaletteBarreLaterale.ParDefaut ? "Recommandé" : string.Empty;
    public bool EstRecommandee => Palette.Cle == PaletteBarreLaterale.ParDefaut;
    public IBrush Fond { get; } = Brush.Parse(palette.Fond);
    public IBrush Encre { get; } = Brush.Parse(palette.EncreAttenuee);
    public IBrush Actif { get; } = Brush.Parse(palette.Actif);

    [ObservableProperty]
    public partial bool EstSelectionnee { get; set; } = estSelectionnee;
}
