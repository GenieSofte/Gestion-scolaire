using System;
using System.IO;
using System.Threading.Tasks;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>
/// Filet de sécurité de dernier recours (RAPPORT.md §81) : avant ce chantier, aucun gestionnaire
/// global n'existait nulle part dans l'application — une exception non observée (ex. une méthode
/// de commande asynchrone générée par <c>[RelayCommand]</c> qui jette sans try/catch : l'infrastructure
/// <c>AsyncRelayCommand</c> de CommunityToolkit.Mvvm l'avale silencieusement par défaut, sans la
/// relancer ni la journaliser) ou un vrai plantage du thread UI disparaissait sans aucune trace,
/// perçu par l'utilisateur comme un gel ou un plantage sans explication possible. Ce journal ne
/// cherche pas à empêcher le plantage (souvent impossible une fois <c>IsTerminating</c> vrai) ni à
/// réparer quoi que ce soit : il garantit seulement qu'une trace exploitable survit sur disque pour
/// le diagnostic, là où il n'y en avait aucune.</summary>
public static class JournalErreursFatales
{
    /// <summary>AUDIT W15 : le texte d'une exception peut citer des données de l'école ; gardé 7 jours au lieu de 30.</summary>
    private static readonly TimeSpan DureeDeConservation = TimeSpan.FromDays(7);

    public static void Installer()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Consigner("AppDomain.UnhandledException", args.ExceptionObject as Exception);

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Consigner("TaskScheduler.UnobservedTaskException", args.Exception);
            // Empêche .NET de considérer cette exception comme réellement non observée (évite tout
            // comportement additionnel selon la configuration du runtime) : nous venons de la
            // consigner, elle est désormais traitée.
            args.SetObserved();
        };
    }

    private static void Consigner(string origine, Exception? exception)
    {
        // Dernier recours déjà en train de gérer un plantage ou une exception non observée : un
        // échec de journalisation elle-même (disque plein, dossier verrouillé...) ne doit jamais
        // aggraver la situation ni empêcher le processus de terminer normalement sa séquence
        // d'arrêt — avalée intentionnellement, rien d'autre ne peut raisonnablement en être fait ici.
        try
        {
            var dossier = Path.Combine(DossierDonneesLocal.Resoudre(), "journaux-plantage");
            Directory.CreateDirectory(dossier);

            NettoyerLesJournauxPerimes(dossier);

            var chemin = Path.Combine(dossier, $"plantage-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.log");
            File.WriteAllText(chemin, $"{DateTime.UtcNow:O} — {origine}{Environment.NewLine}{exception}");
        }
        catch
        {
        }
    }

    private static void NettoyerLesJournauxPerimes(string dossier)
    {
        var seuil = DateTime.UtcNow - DureeDeConservation;
        foreach (var fichier in Directory.EnumerateFiles(dossier, "plantage-*.log"))
        {
            if (File.GetLastWriteTimeUtc(fichier) < seuil)
            {
                File.Delete(fichier);
            }
        }
    }
}
