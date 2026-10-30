using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Stages;
using Xunit;

namespace GenieSoft.Client.Tests;

[Collection("État applicatif statique séquentiel")]
public class StagesListeViewModelTests
{
    private sealed class FakeStages : IStageRepository
    {
        public List<StageApiDto> Items = [];
        public List<Guid> StagesArchives { get; } = [];
        public List<Guid> StagesReactives { get; } = [];

        public Task<IReadOnlyList<StageApiDto>> ObtenirStagesAsync(Guid? eleveId, Guid? classeId, Guid? anneeScolaireId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StageApiDto>>(Items);
        public Task<Guid> CreerStageAsync(CreerStageApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierStageAsync(Guid stageId, ModifierStageApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task ArchiverStageAsync(Guid stageId, CancellationToken ct)
        {
            StagesArchives.Add(stageId);
            var index = Items.FindIndex(s => s.Id == stageId);
            if (index >= 0) Items[index] = Items[index] with { EstSupprime = true };
            return Task.CompletedTask;
        }

        public Task ReactiverStageAsync(Guid stageId, CancellationToken ct)
        {
            StagesReactives.Add(stageId);
            var index = Items.FindIndex(s => s.Id == stageId);
            if (index >= 0) Items[index] = Items[index] with { EstSupprime = false };
            return Task.CompletedTask;
        }
    }

    private sealed class FakeEleves : IEleveRepository
    {
        public List<EleveApiDto> Items = [];
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>(Items);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasses : IClasseRepository
    {
        public List<ClasseApiDto> Items = [];
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>(Items);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEnseignants : IEnseignantRepository
    {
        public List<EnseignantApiDto> Items = [];
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(Items);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptions : IInscriptionRepository
    {
        public List<InscriptionApiDto> Items = [];
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<InscriptionApiDto>>(Items);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnnees : IAnneeScolaireRepository
    {
        public List<AnneeScolaireApiDto> Items = [];
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(Items);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static StagesListeViewModel CreerViewModelConnecte(FakeStages stages, FakeEleves eleves, FakeClasses classes, FakeEnseignants enseignants)
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new StagesListeViewModel(stages, eleves, classes, enseignants, new FakeInscriptions(), new FakeAnnees());
    }

    private static (FakeStages stages, FakeEleves eleves, FakeClasses classes, FakeEnseignants enseignants) JeuDeDonnees()
    {
        var eleveAVenir = Guid.NewGuid();
        var eleveTermineSansNote = Guid.NewGuid();
        var eleveEvalue = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var profId = Guid.NewGuid();
        var anneeId = Guid.NewGuid();

        var stages = new FakeStages
        {
            Items =
            [
                new(Guid.NewGuid(), eleveAVenir, classeId, anneeId, "Entreprise A", null, "Thème A", profId, "Maître A", null, null,
                    DateTime.Today.AddDays(10), DateTime.Today.AddDays(30), null, 20, null),
                new(Guid.NewGuid(), eleveTermineSansNote, classeId, anneeId, "Entreprise B", null, "Thème B", profId, "Maître B", null, null,
                    DateTime.Today.AddDays(-30), DateTime.Today.AddDays(-10), null, 20, null),
                new(Guid.NewGuid(), eleveEvalue, classeId, anneeId, "Entreprise C", null, "Thème C", profId, "Maître C", null, null,
                    DateTime.Today.AddDays(-60), DateTime.Today.AddDays(-40), 15m, 20, null),
            ],
        };
        var eleves = new FakeEleves
        {
            Items =
            [
                new(eleveAVenir, "M-01", "Awa", "Kader", Guid.NewGuid(), true),
                new(eleveTermineSansNote, "M-02", "Boubacar", "Garba", Guid.NewGuid(), true),
                new(eleveEvalue, "M-03", "Zeinabou", "Moussa", Guid.NewGuid(), true),
            ],
        };
        var classes = new FakeClasses { Items = [new(classeId, "TCO 3", Guid.NewGuid(), null, anneeId, 30, CycleApi.Lycee, TypeEnseignementApi.Professionnel, null)] };
        var enseignants = new FakeEnseignants { Items = [new(profId, "Amadou", "Ibrahim", Guid.NewGuid(), true, null, null, null, null, null)] };

        return (stages, eleves, classes, enseignants);
    }

    [Fact]
    public void ChargerAsync_projette_les_lignes_avec_les_noms_resolus()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);

            Assert.Equal(3, vm.LignesAffichees.Count);
            Assert.Contains(vm.LignesAffichees, l => l.EleveNom == "Awa Kader" && l.ClasseNom == "TCO 3" && l.TuteurPedagogiqueNom == "Amadou Ibrahim");
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void FiltreTerminesSansNote_ne_montre_que_les_stages_termines_sans_note()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);

            vm.FiltreStatut = FiltreStatutStage.TerminesSansNote;

            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Boubacar Garba", vm.LignesAffichees[0].EleveNom);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void FiltreEvalues_ne_montre_que_les_stages_notes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);

            vm.FiltreStatut = FiltreStatutStage.Evalues;

            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Zeinabou Moussa", vm.LignesAffichees[0].EleveNom);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void FermerConsultation_vide_LigneConsultee()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);
            vm.LigneConsultee = vm.LignesAffichees.First();

            vm.FermerConsultationCommand.Execute(null);

            Assert.Null(vm.LigneConsultee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new StagesListeViewModel();

        Assert.NotNull(vm);
    }

    [Fact]
    public void TermeRechercheFiltreParEleveEntrepriseOuTheme()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);

            vm.TermeRecherche = "entreprise b";

            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Boubacar Garba", vm.LignesAffichees[0].EleveNom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void TrierParDateInverseLOrdre()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);
            var premierAvant = vm.LignesAffichees[0].EleveNom;

            vm.TrierParDateCommand.Execute(null);

            Assert.NotEqual(premierAvant, vm.LignesAffichees[0].EleveNom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void CocherUneLigneMetAJourNombreSelectionnesEtBarreSelectionVisible()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);

            Assert.False(vm.BarreSelectionVisible);

            vm.LignesAffichees[0].EstSelectionne = true;

            Assert.Equal(1, vm.NombreSelectionnes);
            Assert.True(vm.BarreSelectionVisible);

            vm.AnnulerSelectionCommand.Execute(null);

            Assert.Equal(0, vm.NombreSelectionnes);
            Assert.False(vm.BarreSelectionVisible);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    // ---------- Pagination (2026-10-05, §52) ----------

    private static (FakeStages stages, FakeEleves eleves, FakeClasses classes, FakeEnseignants enseignants) JeuDeDonneesAvecNStages(int n)
    {
        var classeId = Guid.NewGuid();
        var profId = Guid.NewGuid();
        var anneeId = Guid.NewGuid();

        var stages = new List<StageApiDto>();
        var eleves = new List<EleveApiDto>();
        for (var i = 1; i <= n; i++)
        {
            var eleveId = Guid.NewGuid();
            eleves.Add(new(eleveId, $"M-{i:D3}", $"Eleve{i:D2}", "X", Guid.NewGuid(), true));
            stages.Add(new(Guid.NewGuid(), eleveId, classeId, anneeId, $"Entreprise {i:D2}", null, "Thème", profId, "Maître", null, null,
                DateTime.Today.AddDays(-i), DateTime.Today.AddDays(30 - i), null, 20, null));
        }

        return (
            new FakeStages { Items = stages },
            new FakeEleves { Items = eleves },
            new FakeClasses { Items = [new(classeId, "TCO 3", Guid.NewGuid(), null, anneeId, 30, CycleApi.Lycee, TypeEnseignementApi.Professionnel, null)] },
            new FakeEnseignants { Items = [new(profId, "Amadou", "Ibrahim", Guid.NewGuid(), true, null, null, null, null, null)] });
    }

    [Fact]
    public void PaginationDecoupeEnPagesDe20EtLesBoutonsReflettentLesBornes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonneesAvecNStages(25);
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);

            Assert.Equal(2, vm.NombreDePages);
            Assert.Equal(1, vm.PageActuelle);
            Assert.Equal(20, vm.LignesAffichees.Count);
            Assert.False(vm.PagePrecedenteCommand.CanExecute(null));
            Assert.True(vm.PageSuivanteCommand.CanExecute(null));
            Assert.Equal("Affichage de 1 à 20 sur 25 stage(s)", vm.TexteAffichage);

            vm.PageSuivanteCommand.Execute(null);

            Assert.Equal(2, vm.PageActuelle);
            Assert.Equal(5, vm.LignesAffichees.Count);
            Assert.True(vm.PagePrecedenteCommand.CanExecute(null));
            Assert.False(vm.PageSuivanteCommand.CanExecute(null));
            Assert.Equal("Affichage de 21 à 25 sur 25 stage(s)", vm.TexteAffichage);

            vm.PagePrecedenteCommand.Execute(null);

            Assert.Equal(1, vm.PageActuelle);
            Assert.False(vm.PagePrecedenteCommand.CanExecute(null));
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void ChangerLaRechercheRameneALaPage1()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonneesAvecNStages(25);
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);
            vm.PageSuivanteCommand.Execute(null);
            Assert.Equal(2, vm.PageActuelle);

            vm.TermeRecherche = "Entreprise 01";

            Assert.Equal(1, vm.PageActuelle);
            Assert.Single(vm.LignesAffichees);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void ConstruireExportCsvNExporteQueLesLignesCochees()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);
            vm.LignesAffichees.First(l => l.EleveNom == "Awa Kader").EstSelectionne = true;

            var (nomFichier, contenu) = vm.ConstruireExportCsv();
            var texte = System.Text.Encoding.UTF8.GetString(contenu);

            Assert.StartsWith("stages-", nomFichier);
            Assert.Contains("Awa Kader", texte);
            Assert.DoesNotContain("Boubacar Garba", texte);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Point 9.1 de l'audit (2026-10-19, mécanisme transverse Archiver/Réactiver) —
    /// jusqu'ici l'archivage d'un stage était une suppression logique définitive en
    /// pratique : le socle EntiteBase.Restaurer existait déjà mais n'était câblé à aucun
    /// niveau. Même patron que MatieresListeViewModelArchivageTests (Point 10.1).</summary>
    [Fact]
    public void LeFiltreTousNeMontrePasLesStagesArchives()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var idArchive = stages.Items[0].Id;
            stages.Items[0] = stages.Items[0] with { EstSupprime = true };
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);

            Assert.Equal(2, vm.LignesAffichees.Count);
            Assert.DoesNotContain(vm.LignesAffichees, l => l.Id == idArchive);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void LeFiltreArchivesNeMontreQueLesStagesArchives()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var idArchive = stages.Items[0].Id;
            stages.Items[0] = stages.Items[0] with { EstSupprime = true };
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);

            vm.FiltreStatut = FiltreStatutStage.Archives;

            Assert.Single(vm.LignesAffichees);
            Assert.Equal(idArchive, vm.LignesAffichees[0].Id);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ArchiverAsyncAppelleLeRepositoryPuisRechargeEtAfficheUnMessage()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);
            var ligne = vm.LignesAffichees.First(l => l.EleveNom == "Awa Kader");

            var tache = vm.ArchiverCommand.ExecuteAsync(ligne);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(ligne.Id, Assert.Single(stages.StagesArchives));
            Assert.Equal("Le stage de Awa Kader a été archivé.", vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ReactiverAsyncAppelleLeRepositoryPuisRechargeEtAfficheUnMessage()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (stages, eleves, classes, enseignants) = JeuDeDonnees();
            var idArchive = stages.Items[0].Id;
            stages.Items[0] = stages.Items[0] with { EstSupprime = true };
            var vm = CreerViewModelConnecte(stages, eleves, classes, enseignants);
            vm.FiltreStatut = FiltreStatutStage.Archives;
            var ligne = vm.LignesAffichees.First();

            var tache = vm.ReactiverCommand.ExecuteAsync(ligne);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(idArchive, Assert.Single(stages.StagesReactives));
            Assert.Equal("Le stage de Awa Kader est de nouveau actif.", vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Boutons d'écriture masqués sans le droit du service local (2026-10-30) : un compte qui consulte ne voit pas ce qu'il ne peut pas faire.</summary>
    [Fact]
    public void Creer_modifier_et_archiver_sont_masques_sans_leur_droit()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new StagesListeViewModel();
            Assert.False(vm.PeutCreer);
            Assert.False(vm.PeutModifier);
            Assert.False(vm.PeutArchiver);

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.StageCreer, CodesPermission.StageModifier, CodesPermission.StageArchiver]);
            vm = new StagesListeViewModel();
            Assert.True(vm.PeutCreer);
            Assert.True(vm.PeutModifier);
            Assert.True(vm.PeutArchiver);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
