using System.Runtime.CompilerServices;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Au chargement de l'assemblée, avant tout test : les données du poste partent dans un dossier temporaire, aucun test n'écrit
/// dans la base de l'utilisateur (RAPPORT §226).</summary>
internal static class DossierDonneesDeTestInitialiseur
{
    [ModuleInitializer]
    public static void Initialiser() => DossierDonneesLocal.RedirigerPourTests();
}
