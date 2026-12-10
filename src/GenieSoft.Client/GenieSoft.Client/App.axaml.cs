using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.Views;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        Controls.SelecteurDateFrancais.Activer();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        ConteneurApplication.Initialiser(
            new ServiceCollection().AjouterServicesGenieSoft().ExecuterServicesLocauxHorsFilInterface().BuildServiceProvider());

        AppliquerThemePersiste();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            PurgerImpressions();
            desktop.ShutdownRequested += (_, _) => PurgerImpressions();
            desktop.Exit += (_, _) => Services.MiseAJourPoste.InstallerSiProgramme(); // Travail 14b : « À la fermeture »
            Services.MiseAJourPoste.DemarrerSurveillance();
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel()
            };
            desktop.MainWindow.Opened += (_, _) => Services.ChronoPerformance.NoterDemarrage();
#if DEBUG
            // Les outils de développement n'ont de sens que dans une vraie
            // session bureau interactive. Les attacher depuis Initialize() les
            // attachait aussi en headless, où la ré-attache fait tomber toute
            // la suite de tests dès le deuxième [AvaloniaFact].
            this.AttachDeveloperTools();
#endif
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime singleViewFactoryApplicationLifetime)
        {
            singleViewFactoryApplicationLifetime.MainViewFactory = () => new MainView { DataContext = new MainViewModel() };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = new MainView
            {
                DataContext = new MainViewModel()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>AUDIT W4 : bulletins et codes de secours imprimés ne restent pas sur le disque d'une session à l'autre.</summary>
    private static void PurgerImpressions() =>
        Views.Documents.FichiersImpressionBulletins.PurgerTout(
            Views.Documents.FichiersImpressionBulletins.DossierParDefaut, Views.Modals.GenererCodesSecoursView.DossierImpression);

    /// <summary>Applique le thème choisi dans Paramètres → Apparence, persisté
    /// dans "preferences.json" (voir <see cref="PreferencesLocales"/>) — dès
    /// le démarrage, pas seulement quand l'utilisateur revisite l'écran
    /// Paramètres (2026-09-21).</summary>
    private static void AppliquerThemePersiste()
    {
        var theme = PreferencesLocales.Charger().Theme;
        Current!.RequestedThemeVariant = theme switch
        {
            "light" => ThemeVariant.Light,
            "dark" => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
        Services.PaletteBarreLaterale.AppliquerEnregistree(); // Travail 9b
    }
}