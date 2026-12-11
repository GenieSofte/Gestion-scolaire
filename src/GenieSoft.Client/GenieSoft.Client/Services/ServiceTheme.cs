using System;
using Avalonia;
using Avalonia.Styling;
using GenieSoft.Client.Configuration;

namespace GenieSoft.Client.Services;

/// <summary>
/// Source de vérité unique pour le thème clair/sombre/système de ce poste —
/// extrait de <see cref="GenieSoft.Client.ViewModels.Parametres.ParametresApparenceViewModel"/>
/// (RAPPORT.md) pour que le badge du pied de sidebar (Controls/AppShell,
/// bascule rapide clair/sombre) et l'onglet complet Paramètres > Apparence
/// partagent exactement la même logique d'application/persistance au lieu
/// de la dupliquer. Même esprit de singleton statique que
/// <see cref="SessionUtilisateur"/>/<see cref="EtatSynchronisation"/>.
/// </summary>
public static class ServiceTheme
{
    /// <summary>Levé après chaque changement de thème, quelle que soit sa
    /// source (badge ou Paramètres) — permet à l'autre de rester à jour s'il
    /// est affiché en même temps (sidebar + contenu de la même AppShell).</summary>
    public static event EventHandler? Changed;

    /// <summary>"light", "dark" ou "system" — jamais recalculé depuis
    /// Application.Current (qui ne distingue pas "jamais choisi" de "choisi
    /// explicitement clair") : c'est PreferencesLocales qui reste la seule
    /// source de vérité, relue une fois pour tout le processus.</summary>
    public static string ThemeSelectionne { get; private set; } = PreferencesLocales.Charger().Theme;

    /// <summary>Applique <paramref name="valeur"/> ("light"/"dark"/"system"),
    /// la persiste dans preferences.json et notifie <see cref="Changed"/>.</summary>
    public static void Definir(string valeur)
    {
        ThemeSelectionne = valeur;

        if (Application.Current is { } app && app.CheckAccess())
        {
            app.RequestedThemeVariant = valeur switch
            {
                "light" => ThemeVariant.Light,
                "dark" => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
        }

        // Travail 9b : on garde les autres préférences du poste (couleur de la barre latérale).
        (PreferencesLocales.Charger() with { Theme = valeur }).Enregistrer();
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Thème sombre effectivement affiché en ce moment — résout
    /// "system" contre <see cref="Application.ActualThemeVariant"/> (le
    /// thème réel du système d'exploitation) plutôt que de le traiter comme
    /// "ni clair ni sombre".</summary>
    public static bool EstSombreActuellement() => ThemeSelectionne switch
    {
        "dark" => true,
        "light" => false,
        _ => Application.Current is { } app && app.CheckAccess() && app.ActualThemeVariant == ThemeVariant.Dark,
    };

    /// <summary>Bascule rapide clair/sombre (badge du pied de sidebar) :
    /// force toujours une valeur EXPLICITE (jamais "system"), même si le
    /// thème actuel suivait le système — comme la plupart des bascules
    /// rapides d'OS (ex. l'éclairage nocturne de Windows outrepasse
    /// explicitement l'automatique au lieu de se contenter de le couper).</summary>
    public static void Basculer() => Definir(EstSombreActuellement() ? "light" : "dark");
}
