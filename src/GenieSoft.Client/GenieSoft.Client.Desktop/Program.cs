using System;
using Avalonia;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.Desktop;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        // RAPPORT.md §81 : avant tout le reste, pour capter même un plantage pendant
        // l'initialisation d'Avalonia elle-même.
        JournalErreursFatales.Installer();
        ChronoPerformance.Demarrer(); // Travail 11b

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
