using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Views.Classes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Point 7.4 de l'audit : le bouton « Dupliquer 2025-2026 » de la liste des classes était
/// inerte et son année écrite en dur. Il porte désormais le libellé de l'année en cours,
/// copie la structure vers l'année suivante après confirmation, et explique pourquoi il
/// est indisponible quand il ne peut pas servir.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ClassesListeViewModelDuplicationTests
{
    private static readonly Guid IdNiveau = Guid.NewGuid();
    private static readonly Guid IdEnseignant = Guid.NewGuid();
    private static readonly Guid IdMatiere = Guid.NewGuid();
    private static readonly Guid IdClasse6A = Guid.NewGuid();
    private static readonly Guid IdClasse6B = Guid.NewGuid();

    private static readonly AnneeScolaireApiDto AnneeEnCours = new(
        Guid.NewGuid(), "2025-2026", DateTime.Today.AddDays(-100), DateTime.Today.AddDays(100));
    private static readonly AnneeScolaireApiDto AnneeSuivante = new(
        Guid.NewGuid(), "2026-2027", DateTime.Today.AddDays(150), DateTime.Today.AddDays(500));

    private sealed class FakeClasseRepository(IReadOnlyList<ClasseApiDto> classes) : IClasseRepository
    {
        public List<CreerClasseApiRequest> Creations { get; } = [];
        public bool RefuserTout { get; set; }

        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(classes);

        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
        {
            if (RefuserTout) throw new DomainException("Vous n'avez pas le droit de créer une classe.");
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public List<CreerAffectationEnseignantApiRequest> Creations { get; } = [];

        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>(
                [new AffectationEnseignantApiDto(Guid.NewGuid(), IdEnseignant, IdClasse6A, IdMatiere, AnneeEnCours.Id, 2m, 4m, true)]);

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
        {
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([new MatiereApiDto(IdMatiere, "Mathématiques", null)]);

        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(
                [new EnseignantApiDto(IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null)]);

        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository(IReadOnlyList<AnneeScolaireApiDto> annees) : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult(annees);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static ClasseApiDto Classe(Guid id, string nom, Guid anneeId, bool archivee = false) =>
        new(id, nom, IdNiveau, null, anneeId, 30, CycleApi.College, TypeEnseignementApi.General, "Salle 1", archivee);

    private static (ClassesListeViewModel Vm, FakeClasseRepository Classes, FakeAffectationRepository Affectations) CreerViewModel(
        IReadOnlyList<AnneeScolaireApiDto> annees, IReadOnlyList<ClasseApiDto>? classes = null, string[]? permissions = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions ?? [CodesPermission.ClasseCreer]);
        var repoClasses = new FakeClasseRepository(classes ??
        [
            Classe(IdClasse6A, "6ème A", AnneeEnCours.Id),
            Classe(IdClasse6B, "6ème B", AnneeEnCours.Id, archivee: true),
        ]);
        var affectations = new FakeAffectationRepository();
        var vm = new ClassesListeViewModel(
            repoClasses, affectations, new FakeInscriptionRepository(), new FakeMatiereRepository(),
            new FakeEnseignantRepository(), new FakeAnneeScolaireRepository(annees));
        return (vm, repoClasses, affectations);
    }

    [Fact]
    public void LeBoutonPorteLeLibelleDeLAnneeEnCoursEtEstDisponible()
    {
        try
        {
            var (vm, _, _) = CreerViewModel([AnneeEnCours, AnneeSuivante]);

            Assert.Equal("Préparer 2026-2027", vm.TexteBoutonDupliquer);
            Assert.True(vm.PeutDupliquer);
            Assert.Null(vm.RaisonDupliquerIndisponible);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void SansAnneeSuivanteLeBoutonEstIndisponibleEtExpliquePourquoi()
    {
        try
        {
            var (vm, _, _) = CreerViewModel([AnneeEnCours]);

            Assert.False(vm.PeutDupliquer);
            Assert.False(vm.DupliquerAnneeCommand.CanExecute(null));
            Assert.Equal("Aucune année n'est en préparation après 2025-2026. Créez d'abord l'année suivante dans Paramètres › Académique.", vm.RaisonDupliquerIndisponible);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void SansClasseActiveADupliquerLeBoutonEstIndisponible()
    {
        try
        {
            var (vm, _, _) = CreerViewModel([AnneeEnCours, AnneeSuivante],
                [Classe(IdClasse6B, "6ème B", AnneeEnCours.Id, archivee: true)]);

            Assert.False(vm.PeutDupliquer);
            Assert.Equal("2025-2026 n'a aucune classe active à dupliquer.", vm.RaisonDupliquerIndisponible);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void SansLeDroitDeCreerUneClasseLeBoutonEstIndisponible()
    {
        try
        {
            var (vm, _, _) = CreerViewModel([AnneeEnCours, AnneeSuivante], permissions: []);

            Assert.False(vm.PeutDupliquer);
            Assert.Equal("Vous n'avez pas le droit de créer une classe. Demandez à un administrateur de le faire.", vm.RaisonDupliquerIndisponible);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ConfirmerCopieLaStructureVersLAnneeSuivanteEtAfficheLeBilan()
    {
        try
        {
            var (vm, classes, affectations) = CreerViewModel([AnneeEnCours, AnneeSuivante]);

            var tache = vm.DupliquerAnneeCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            Assert.Equal("Préparer 2026-2027 à partir de 2025-2026 ?", modal.Titre);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            var passer = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif); // Travail 24e
            Assert.Equal("Passer à 2026-2027 ?", passer.Titre);
            passer.AnnulerCommand.Execute(null);
            await tache;

            var creation = Assert.Single(classes.Creations);
            Assert.Equal("6ème A", creation.Nom);
            Assert.Equal(AnneeSuivante.Id, creation.AnneeScolaireId);
            var affectation = Assert.Single(affectations.Creations);
            Assert.True(affectation.ProfesseurPrincipal);
            Assert.Equal(AnneeSuivante.Id, affectation.AnneeScolaireId);
            Assert.Equal("1 classe a été dupliquée de 2025-2026 vers 2026-2027, avec 1 affectation d'enseignant.", vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task AnnulerNeCreeRien()
    {
        try
        {
            var (vm, classes, _) = CreerViewModel([AnneeEnCours, AnneeSuivante]);

            var tache = vm.DupliquerAnneeCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            modal.AnnulerCommand.Execute(null);
            await tache;

            Assert.Empty(classes.Creations);
            Assert.Null(vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task UneClasseDejaPresenteDansLAnneeSuivanteEstAnnonceeSansDoublon()
    {
        try
        {
            var (vm, classes, _) = CreerViewModel([AnneeEnCours, AnneeSuivante],
            [
                Classe(IdClasse6A, "6ème A", AnneeEnCours.Id),
                Classe(Guid.NewGuid(), "6ème A", AnneeSuivante.Id),
            ]);

            await vm.DupliquerAnneeCommand.ExecuteAsync(null);

            Assert.Null(ServiceModal.Instance.ModalActif); // Travail 24e : l'aperçu dit tout de suite qu'il n'y a rien à faire
            Assert.Empty(classes.Creations);
            Assert.Equal("Rien à dupliquer : toutes les classes de 2025-2026 existent déjà en 2026-2027.", vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task SiRienNePeutEtreCopieLaModaleExpliqueLEchecSansMessageDeSucces()
    {
        try
        {
            var (vm, classes, _) = CreerViewModel([AnneeEnCours, AnneeSuivante]);
            classes.RefuserTout = true;

            var tache = vm.DupliquerAnneeCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);

            Assert.Equal("L'action a échoué : Aucune classe n'a pu être dupliquée. 6ème A : Vous n'avez pas le droit de créer une classe.", modal.MessageErreur);
            Assert.Null(vm.MessageConfirmation);

            modal.AnnulerCommand.Execute(null);
            await tache;
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>§219 : « Préparer 2026-2027 » tient en entier dans la barre d'outils, de 1500 à 700 px. Captures dans CAPTURES_CLASSES si posée.</summary>
    [AvaloniaTheory]
    [InlineData(1500)]
    [InlineData(1280)]
    [InlineData(1100)]
    [InlineData(700)]
    public void Le_bouton_Preparer_tient_en_entier_a_chaque_largeur(double largeur)
    {
        try
        {
            var (vm, _, _) = CreerViewModel([AnneeEnCours, AnneeSuivante]);
            var vue = new ClassesListeView { DataContext = vm };
            var fenetre = new Window { Width = largeur, Height = 800, Content = vue };
            fenetre.Show();
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var image = fenetre.CaptureRenderedFrame();

            var texte = vue.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Préparer 2026-2027");
            Assert.True(texte.IsEffectivelyVisible, "Le bouton Préparer est caché.");
            var bouton = texte.GetVisualAncestors().OfType<Button>().First();
            Assert.True(texte.DesiredSize.Width <= texte.Bounds.Width + 0.5, $"Libellé coupé à {largeur} px ({texte.DesiredSize.Width:0} > {texte.Bounds.Width:0}).");
            var droite = bouton.TranslatePoint(new Point(bouton.Bounds.Width, 0), vue)!.Value.X;
            Assert.True(droite <= vue.Bounds.Width + 0.5, $"Le bouton déborde à {largeur} px ({droite:0} > {vue.Bounds.Width:0}).");

            var dossier = Environment.GetEnvironmentVariable("CAPTURES_CLASSES");
            if (!string.IsNullOrEmpty(dossier))
            {
                System.IO.Directory.CreateDirectory(dossier);
                image!.Save(System.IO.Path.Combine(dossier, $"classes-preparer-{largeur:0}.png"));
            }
            fenetre.Close();
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
