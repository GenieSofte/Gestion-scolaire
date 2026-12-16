using System.Runtime.CompilerServices;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Data;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Initialise <see cref="ConteneurApplication"/> au chargement de l'assemblée
/// de test, avant l'exécution de tout test — <c>[Fact]</c> ou
/// <c>[AvaloniaFact]</c>. Sans ceci, seul le bootstrap Avalonia headless
/// (<see cref="TestAppBuilder"/>, déclenché par le premier <c>[AvaloniaFact]</c>
/// exécuté) initialise le conteneur, ce qui ne garantit rien pour un
/// <c>[Fact]</c> classique construisant un ViewModel migré si xUnit
/// l'exécute avant tout <c>[AvaloniaFact]</c> — c'est exactement le bug
/// trouvé et corrigé le 2026-09-28 (voir RAPPORT.md §24) dans
/// ContexteFicheEleveTests/ElevesFicheViewModelPortailsTests. Ce
/// <see cref="ModuleInitializerAttribute"/> rend l'initialisation
/// déterministe pour tous les tests futurs, sans dépendre de l'ordre
/// d'exécution ni de la présence d'un <c>[AvaloniaFact]</c>. Le bootstrap
/// Avalonia réinitialise ensuite le conteneur avec un fournisseur
/// équivalent (mêmes 33 enregistrements) — sans effet observable, les deux
/// résolvent les mêmes types concrets.
/// Avant tout le reste, les données du poste partent dans un dossier temporaire : aucun test n'écrit dans la base de l'utilisateur
/// (RAPPORT §226). Dans le même initialiseur, pour que l'ordre soit garanti.
/// </summary>
internal static class ConteneurDeTestInitialiseur
{
    [ModuleInitializer]
    public static void Initialiser()
    {
        DossierDonneesLocal.RedirigerPourTests();
        ConteneurApplication.Initialiser(new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider());
    }
}
