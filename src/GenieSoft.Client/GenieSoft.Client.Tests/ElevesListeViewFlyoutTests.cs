using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.Views.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Revue finale du ModalHost, Fix 7. Le bouton "Archiver" ajouté à
/// ElevesListeView.axaml (Task 7, preuve du ModalHost) relie sa Command via
/// <c>((vm:ElevesListeViewModel)DataContext).ArchiverCommand, ElementName=ListeEleves</c>
/// depuis L'INTÉRIEUR du Content d'un Button.Flyout — donc, une fois le
/// Flyout ouvert, dans le Popup qui l'héberge, un arbre visuel séparé de
/// celui de la ListBox nommée "ListeEleves". La compilation XAML garantit que
/// la syntaxe est valide, jamais que la résolution de NameScope à
/// L'EXÉCUTION retrouve effectivement l'élément nommé depuis ce Popup — si
/// elle échouait silencieusement, Command resterait null et le bouton ne
/// ferait rien, sans la moindre erreur de compilation ni d'exécution.
///
/// Ce test ouvre RÉELLEMENT le Flyout (seul moyen fiable de forcer Avalonia à
/// matérialiser le Popup et à évaluer ses bindings, plutôt que d'inspecter
/// Flyout.Content à froid, ce qui ne prouverait rien sur l'évaluation
/// effective des bindings) puis vérifie que le bouton "Archiver" qu'il
/// contient expose bien, une fois résolue, LA MÊME instance de commande que
/// ElevesListeViewModel.ArchiverCommand.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesListeViewFlyoutTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>(
            [
                new EleveApiDto(Guid.NewGuid(), "M-0001", "Awa", "Kader", Guid.NewGuid(), true, "Féminin", new DateTime(2012, 3, 15)),
            ]);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
            => Task.CompletedTask;
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(Guid.NewGuid(), "INACTIF", "Inactif", true),
            ]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    [AvaloniaFact]
    public void LeBoutonArchiverDuFlyoutResoutSaCommandeViaElementName()
    {
        // SessionUtilisateur est un état global partagé entre tests (voir
        // SessionUtilisateurTests.cs) : on repart d'un état déconnecté connu,
        // et on le referme systématiquement dans le finally, pour ne pas
        // laisser fuiter une session « connectée » vers un autre test.
        SessionUtilisateur.Fermer();
        try
        {
            // ElevesListeView.axaml construit un ElevesListeViewModel réel
            // par défaut (<vm:ElevesListeViewModel />), dont le constructeur
            // construit lui-même un vrai ServiceEleves() -> ServiceApiBase()
            // -> ConfigurationClient.Actuelle, qui lève FileNotFoundException
            // si aucun "client.settings.json" n'existe à côté du binaire de
            // test (ce qui est le cas ici). ConfigurationClientDeTest (déjà
            // utilisé par ServiceAuthLocaleTests.cs) contourne ce fichier —
            // nécessaire même si on reste déconnecté juste après, car
            // l'exception se produit AVANT la garde EstConnecte de
            // ChargerElevesAsync, dans le constructeur de ServiceEleves lui-même.
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());

            // La vue seule (avec ce DataContext par défaut jetable) :
            // construite ICI, PENDANT qu'on est déconnecté, pour que son
            // ChargerElevesAsync interne s'arrête ensuite à la garde
            // "!SessionUtilisateur.EstConnecte" sans tenter un vrai appel
            // réseau (voir ElevesListeViewModel.ChargerElevesAsync).
            var vue = new ElevesListeView();

            // On se connecte SEULEMENT ensuite, avant de construire NOTRE
            // ElevesListeViewModel adossé aux deux fakes ci-dessus — son
            // constructeur déclenche ChargerElevesAsync, qui, connecté,
            // appelle bien le repository (le fake, synchrone car
            // Task.FromResult est déjà terminée : await sur une tâche déjà
            // terminée continue de façon synchrone, donc Lignes est déjà
            // peuplé au retour du constructeur).
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Fix 7", [CodesPermission.EleveChangerStatut]);
            var vm = new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository());
            Assert.Single(vm.Lignes);

            vue.DataContext = vm;

            var fenetre = new Window { Width = 900, Height = 600, Content = vue };
            fenetre.Show();
            fenetre.Measure(new Size(900, 600));
            fenetre.Arrange(new Rect(0, 0, 900, 600));

            var listeEleves = vue.FindControl<ListBox>("ListeEleves");
            Assert.NotNull(listeEleves);

            // Le bouton "⋯" (Classes="ghost icon sm") de la seule ligne
            // réalisée : identifié par la présence d'un Flyout non nul, pas
            // par ses classes CSS (fragile si elles changent), puisqu'il n'y
            // en a qu'un seul par ligne et une seule ligne dans ce test.
            var boutonPlus = listeEleves!.GetVisualDescendants()
                .OfType<Button>()
                .FirstOrDefault(b => b.Flyout is Flyout);
            Assert.True(boutonPlus is not null,
                "Aucun bouton avec Flyout trouvé dans la ligne réalisée — le conteneur de " +
                "la ListBox ne s'est pas matérialisé, ou la structure de la ligne a changé.");

            var flyout = (Flyout)boutonPlus!.Flyout!;

            // Ouverture RÉELLE (pas une inspection à froid de flyout.Content) :
            // c'est l'ouverture qui matérialise le Popup et déclenche
            // l'évaluation des bindings de son contenu, exactement comme un
            // clic utilisateur sur le bouton "⋯" le ferait.
            flyout.ShowAt(boutonPlus);

            var contenuFlyout = flyout.Content as Control;
            Assert.NotNull(contenuFlyout);

            var texteArchiver = contenuFlyout!.GetVisualDescendants()
                .OfType<TextBlock>()
                .FirstOrDefault(t => t.Text == "Archiver");
            Assert.True(texteArchiver is not null,
                "Aucun TextBlock \"Archiver\" trouvé dans le contenu ouvert du Flyout.");

            var boutonArchiver = texteArchiver!.GetVisualAncestors().OfType<Button>().FirstOrDefault();
            Assert.True(boutonArchiver is not null,
                "Le TextBlock \"Archiver\" n'est enveloppé par aucun Button ancêtre.");

            // Le cœur du Fix 7 : la Command doit s'être réellement résolue —
            // pas null (ce que rendrait un ElementName non trouvé) — et être
            // EXACTEMENT ArchiverCommand de notre ViewModel, pas une commande
            // d'un autre DataContext ambiant (ce que rendrait, par exemple,
            // une résolution accidentelle vers l'EleveLigne du Binding local).
            Assert.NotNull(boutonArchiver!.Command);
            Assert.Same(vm.ArchiverCommand, boutonArchiver.Command);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
