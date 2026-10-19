using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) :
/// DocumentsViewModel agrège désormais Reçus + Bulletins publiés + Documents
/// générés réels au lieu des 7 lignes figées de la première transcription.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class DocumentsViewModelTests
{
    private static readonly Guid IdEleve = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdPeriode = Guid.NewGuid();
    private static readonly Guid IdInscription = Guid.NewGuid();

    private static readonly EleveApiDto Eleve = new(IdEleve, "NE-0107", "Aminata", "Souleymane", Guid.NewGuid(), true);
    private static readonly ClasseApiDto Classe = new(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null);
    private static readonly InscriptionApiDto Inscription = new(IdInscription, IdEleve, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);
    private static readonly AnneeScolaireApiDto Annee = new(IdAnnee, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));
    private static readonly PeriodeNotationApiDto Periode = new(IdPeriode, IdAnnee, "Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 1), false, false);

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>([Eleve]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>([Classe]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([Inscription]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeRecuRepository(IReadOnlyList<RecuApiDto> recus) : IRecuRepository
    {
        public Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct) => Task.FromResult(recus);
    }

    private sealed class FakeBulletinRepository(IReadOnlyList<BulletinApiDto> bulletins) : IBulletinRepository
    {
        public Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct) => Task.FromResult(bulletins);
        public Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct) => throw new NotSupportedException();
        public Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodeNotationRepository : IPeriodeNotationRepository
    {
        public Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PeriodeNotationApiDto>>([Periode]);
        public Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([Annee]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeDocumentGenereRepository(List<DocumentGenereApiDto> documents) : IDocumentGenereRepository
    {
        public Guid? DernierSupprime { get; private set; }

        public Task<IReadOnlyList<DocumentGenereApiDto>> ObtenirDocumentsGeneresAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<DocumentGenereApiDto>>(documents);

        public Task<Guid> CreerDocumentGenereAsync(CreerDocumentGenereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task SupprimerDocumentGenereAsync(Guid id, CancellationToken ct)
        {
            DernierSupprime = id;
            documents.RemoveAll(d => d.Id == id);
            return Task.CompletedTask;
        }
    }

    private static DocumentsViewModel CreerViewModel(
        IReadOnlyList<RecuApiDto>? recus = null, IReadOnlyList<BulletinApiDto>? bulletins = null,
        IReadOnlyList<DocumentGenereApiDto>? documentsGeneres = null, FakeDocumentGenereRepository? repositoryDocumentsGeneres = null)
        => new(
            new FakeEleveRepository(), new FakeClasseRepository(), new FakeInscriptionRepository(),
            new FakeRecuRepository(recus ?? []), new FakeBulletinRepository(bulletins ?? []),
            new FakePeriodeNotationRepository(), new FakeAnneeScolaireRepository(),
            repositoryDocumentsGeneres ?? new FakeDocumentGenereRepository((documentsGeneres ?? []).ToList()));

    private static async Task AttendreChargementAsync(DocumentsViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Chargement_agrege_recus_bulletins_publies_et_documents_generes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var recus = new List<RecuApiDto> { new(Guid.NewGuid(), "REC-2026-000042", IdEleve, null, 60000m, null, new DateTime(2026, 9, 2), null, false, null) };
            var bulletinPublie = new BulletinApiDto(Guid.NewGuid(), IdInscription, IdPeriode, IdEleve, IdClasse, 1, StatutBulletinApi.Publie, [], null);
            var bulletinBrouillon = new BulletinApiDto(Guid.NewGuid(), IdInscription, IdPeriode, IdEleve, IdClasse, 1, StatutBulletinApi.Genere, [], null);
            var documentGenere = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "attestation_scolarite", null, new DateTime(2026, 9, 1), null);

            var vm = CreerViewModel(recus, [bulletinPublie, bulletinBrouillon], [documentGenere]);
            await AttendreChargementAsync(vm);

            Assert.Null(vm.ErreurChargement);
            Assert.Equal(3, vm.Lignes.Count);
            Assert.Contains(vm.Lignes, l => l.Type == TypeDocument.Recu && l.Nom == "Reçu N° REC-2026-000042");
            Assert.Contains(vm.Lignes, l => l.Type == TypeDocument.Bulletin);
            Assert.Contains(vm.Lignes, l => l.Type == TypeDocument.Attestation);
            Assert.All(vm.Lignes, l => Assert.Equal("Aminata Souleymane", l.NomEleve));
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Filtre_de_type_ne_retient_que_le_type_choisi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var recus = new List<RecuApiDto> { new(Guid.NewGuid(), "REC-2026-000042", IdEleve, null, 60000m, null, new DateTime(2026, 9, 2), null, false, null) };
            var documentGenere = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);

            var vm = CreerViewModel(recus, documentsGeneres: [documentGenere]);
            await AttendreChargementAsync(vm);

            vm.OptionFiltreTypeSelectionnee = vm.OptionsFiltreType[2]; // "Reçus"

            Assert.Single(vm.Lignes);
            Assert.Equal(TypeDocument.Recu, vm.Lignes[0].Type);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConstruireDocumentTexte_contient_les_donnees_reelles_de_leleve()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var documentGenere = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "attestation_scolarite", null, new DateTime(2026, 9, 1), null);
            var vm = CreerViewModel(documentsGeneres: [documentGenere]);
            await AttendreChargementAsync(vm);

            var ligne = Assert.Single(vm.Lignes);
            var (nomFichier, contenu) = vm.ConstruireDocumentTexte(ligne);
            var texte = System.Text.Encoding.UTF8.GetString(contenu);

            Assert.EndsWith(".txt", nomFichier);
            Assert.Contains("Aminata Souleymane", texte);
            Assert.Contains("NE-0107", texte);
            Assert.Contains("3ème A", texte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Voir_un_recu_pose_le_contexte_et_navigue()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var recus = new List<RecuApiDto> { new(Guid.NewGuid(), "REC-2026-000042", IdEleve, null, 60000m, null, new DateTime(2026, 9, 2), null, false, null) };
            var vm = CreerViewModel(recus);
            await AttendreChargementAsync(vm);

            string? cleNavigation = null;
            vm.NavigationDemandee += (_, cle) => cleNavigation = cle;

            var ligne = Assert.Single(vm.Lignes);
            vm.VoirCommand.Execute(ligne);

            Assert.Equal("recu", cleNavigation);
            Assert.Equal(recus[0].Id, ContexteRecu.Prochain);
            ContexteRecu.Prochain = null;
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConstruireExportCsv_ne_contient_que_les_lignes_selectionnees()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var recus = new List<RecuApiDto>
            {
                new(Guid.NewGuid(), "REC-2026-000042", IdEleve, null, 60000m, null, new DateTime(2026, 9, 2), null, false, null),
            };
            var documentGenere = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);

            var vm = CreerViewModel(recus, documentsGeneres: [documentGenere]);
            await AttendreChargementAsync(vm);

            var ligneRecu = vm.Lignes.Single(l => l.Type == TypeDocument.Recu);
            ligneRecu.EstSelectionne = true;

            var (_, contenu) = vm.ConstruireExportCsv();
            var texte = System.Text.Encoding.UTF8.GetString(contenu);

            Assert.Contains("REC-2026-000042", texte);
            Assert.DoesNotContain("Certificat", texte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Supprimer_un_document_genere_le_retire_et_affiche_un_message_de_confirmation()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var documentGenere = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "attestation_scolarite", null, new DateTime(2026, 9, 1), null);
            var repository = new FakeDocumentGenereRepository([documentGenere]);
            var vm = CreerViewModel(repositoryDocumentsGeneres: repository);
            await AttendreChargementAsync(vm);

            var ligne = Assert.Single(vm.Lignes);

            // SupprimerAsync attend que la modale de confirmation se ferme (ServiceModal.ConfirmerAsync) :
            // ne pas l'attendre tout de suite, même patron qu'ElevesListeViewModelReactivationTests.
            var tache = vm.SupprimerCommand.ExecuteAsync(ligne);
            var confirmation = Assert.IsType<GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await confirmation.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(documentGenere.Id, repository.DernierSupprime);
            Assert.Empty(vm.Lignes);
            Assert.NotNull(vm.MessageConfirmation);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Pagination_limite_a_20_lignes_par_page()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var documents = Enumerable.Range(0, 25)
                .Select(i => new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "attestation_scolarite", null, new DateTime(2026, 9, 1).AddDays(i), null))
                .ToList();

            var vm = CreerViewModel(documentsGeneres: documents);
            await AttendreChargementAsync(vm);

            Assert.Equal(25, vm.Lignes.Count);
            Assert.Equal(20, vm.LignesAffichees.Count);
            Assert.Equal(2, vm.NombreDePages);

            vm.PageSuivanteCommand.Execute(null);

            Assert.Equal(2, vm.PageActuelle);
            Assert.Equal(5, vm.LignesAffichees.Count);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
