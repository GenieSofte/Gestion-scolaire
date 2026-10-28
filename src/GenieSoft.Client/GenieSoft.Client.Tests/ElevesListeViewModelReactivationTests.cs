using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

[Collection("État applicatif statique séquentiel")]
public class ElevesListeViewModelReactivationTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public bool ChangerStatutAppele { get; private set; }
        public Guid? DernierStatutDemande { get; private set; }

        /// <summary>Surchargeable (tests Archiver, qui ont besoin d'un élève
        /// ACTIF) — par défaut l'unique élève inactif historique de ce
        /// fichier, pour ne rien changer aux tests Réactiver existants.</summary>
        public IReadOnlyList<EleveApiDto> Eleves { get; set; } =
        [
            new EleveApiDto(Guid.NewGuid(), "M-0002", "Oumarou", "Sani", Guid.NewGuid(), false),
        ];

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult(Eleves);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
        {
            ChangerStatutAppele = true;
            DernierStatutDemande = nouveauStatutId;
            return Task.CompletedTask;
        }

        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public static readonly Guid IdActif = Guid.NewGuid();

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(IdActif, "ACTIF", "Actif", true),
                new StatutEleveApiDto(Guid.NewGuid(), "INACTIF", "Inactif", true),
            ]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepositorySansActif : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(Guid.NewGuid(), "INACTIF", "Inactif", true, CompteCommeActif: false),
            ]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Établissement dont le statut inactif porte un code
    /// personnalisé ("SUSPENDU") au lieu de l'exacte chaîne "INACTIF" —
    /// reproduit le bug réel signalé (2026-10-02, "pourquoi archiver cet
    /// élève ne fonctionne pas") : aucun seed ni aucune UI ne garantit qu'un
    /// établissement donné possède un statut de code exactement "INACTIF"
    /// ou "ACTIF".</summary>
    private sealed class FakeStatutEleveRepositoryCodePersonnalise : IStatutEleveRepository
    {
        public static readonly Guid IdSuspendu = Guid.NewGuid();
        public static readonly Guid IdAdmis = Guid.NewGuid();

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(IdAdmis, "ADMIS", "Admis", true, CompteCommeActif: true),
                new StatutEleveApiDto(IdSuspendu, "SUSPENDU", "Suspendu", true, CompteCommeActif: false),
            ]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Reproduit le bug signalé le 2026-10-24 : le statut dont le CODE est
    /// exactement "ACTIF" existe bien, mais il est mal configuré (CompteCommeActif
    /// = false — par ex. créé sans cocher la case dans Paramètres), alors qu'un
    /// AUTRE statut de l'établissement compte réellement comme actif. Avant le
    /// correctif, ReactiverAsync choisissait "ACTIF" par CODE sans jamais vérifier
    /// CompteCommeActif, rendait l'élève INACTIF tout en affichant un message de
    /// succès ("réactivé").</summary>
    private sealed class FakeStatutEleveRepositoryCodeActifMalconfigure : IStatutEleveRepository
    {
        public static readonly Guid IdActifMalconfigure = Guid.NewGuid();
        public static readonly Guid IdAdmisReellementActif = Guid.NewGuid();

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(IdActifMalconfigure, "ACTIF", "Actif", true, CompteCommeActif: false),
                new StatutEleveApiDto(IdAdmisReellementActif, "ADMIS", "Admis", true, CompteCommeActif: true),
            ]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepositoryAucunInactif : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(Guid.NewGuid(), "ADMIS", "Admis", true, CompteCommeActif: true),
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

    [Fact]
    public async Task ReactiverAsyncAppelleChangerStatutAvecLeStatutActifPuisRecharge()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.EleveChangerStatut]);
            var repoEleves = new FakeEleveRepository();
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepository(), new FakeInscriptionRepository(), new FauxServiceFicheEleve());
            var ligne = vm.Lignes.Single();

            await vm.ReactiverCommand.ExecuteAsync(ligne);

            Assert.True(repoEleves.ChangerStatutAppele);
            Assert.Equal(FakeStatutEleveRepository.IdActif, repoEleves.DernierStatutDemande);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ReactiverAsyncSansStatutActifConfigureSignaleUneErreurSansAppelerLApi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.EleveChangerStatut]);
            var repoEleves = new FakeEleveRepository();
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepositorySansActif(), new FakeInscriptionRepository(), new FauxServiceFicheEleve());
            var ligne = vm.Lignes.Single();

            await vm.ReactiverCommand.ExecuteAsync(ligne);

            Assert.False(repoEleves.ChangerStatutAppele);
            // RAPPORT.md §106 : l'échec a son propre message et ne remplace PLUS toute la liste par « Impossible de charger les élèves ».
            Assert.Equal(
                "Oumarou Sani n'a pas pu être réactivé : aucun statut actif n'est configuré. Ajoutez-en un dans Paramètres > Académique > Statuts des élèves.",
                vm.MessageEchec);
            Assert.Null(vm.ErreurChargement);
            Assert.True(vm.EstPret);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ReactiverAsyncIgnoreUnStatutCodeActifMaisMalconfigureEtUtiliseCeluiReellementActif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.EleveChangerStatut]);
            var repoEleves = new FakeEleveRepository();
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepositoryCodeActifMalconfigure(), new FakeInscriptionRepository(), new FauxServiceFicheEleve());
            var ligne = vm.Lignes.Single();

            await vm.ReactiverCommand.ExecuteAsync(ligne);

            Assert.True(repoEleves.ChangerStatutAppele);
            Assert.Equal(FakeStatutEleveRepositoryCodeActifMalconfigure.IdAdmisReellementActif, repoEleves.DernierStatutDemande);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Même bug que ArchiverAsync, symétrique : le statut actif de
    /// cet établissement s'appelle "Admis" (code "ADMIS"), pas "ACTIF".</summary>
    [Fact]
    public async Task ReactiverAsyncAvecUnCodeDeStatutPersonnaliseUtiliseCompteCommeActif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.EleveChangerStatut]);
            var repoEleves = new FakeEleveRepository();
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepositoryCodePersonnalise(), new FakeInscriptionRepository(), new FauxServiceFicheEleve());
            var ligne = vm.Lignes.Single();

            await vm.ReactiverCommand.ExecuteAsync(ligne);

            Assert.True(repoEleves.ChangerStatutAppele);
            Assert.Equal(FakeStatutEleveRepositoryCodePersonnalise.IdAdmis, repoEleves.DernierStatutDemande);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Reproduit précisément le bug signalé par l'utilisateur
    /// (2026-10-02, "pourquoi archiver cet élève ne fonctionne pas") :
    /// le statut inactif de cet établissement s'appelle "Suspendu" (code
    /// "SUSPENDU"), pas "INACTIF" — avant ce correctif, ArchiverAsync ne
    /// cherchait QUE le code exact "INACTIF" et échouait donc
    /// systématiquement dans ce cas, pourtant parfaitement légitime
    /// (StatutEleve.CompteCommeActif = false). Aucun test n'existait pour
    /// ArchiverAsync avant cette revue, succès ou échec.</summary>
    [Fact]
    public async Task ArchiverAsyncAvecUnCodeDeStatutPersonnaliseUtiliseCompteCommeActif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.EleveChangerStatut]);
            var repoEleves = new FakeEleveRepository
            {
                Eleves = [new EleveApiDto(Guid.NewGuid(), "M-0003", "Fatima", "Souley", Guid.NewGuid(), true)],
            };
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepositoryCodePersonnalise(), new FakeInscriptionRepository(), new FauxServiceFicheEleve());
            var ligne = vm.Lignes.Single();

            // ArchiverAsync attend que la modale (avec motif, RAPPORT.md §106) se ferme : ne pas l'attendre tout de suite, sous peine de bloquer
            // indéfiniment avant même que la modale n'ait pu s'ouvrir. Un seul statut inactif (« Suspendu ») : le motif est présélectionné.
            var tache = vm.ArchiverCommand.ExecuteAsync(ligne);
            var modale = Assert.IsType<GenieSoft.Client.ViewModels.Modals.ArchiverEleveViewModel>(ServiceModal.Instance.ModalActif);
            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.True(repoEleves.ChangerStatutAppele);
            Assert.Equal(FakeStatutEleveRepositoryCodePersonnalise.IdSuspendu, repoEleves.DernierStatutDemande);
            Assert.Equal("Le dossier de Fatima Souley a été archivé (motif : Suspendu). Il peut être réactivé à tout moment.", vm.MessageConfirmation);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.ArchiverEleveViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ArchiverAsyncSansAucunStatutInactifSignaleUneErreurSansAppelerLApi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.EleveChangerStatut]);
            var repoEleves = new FakeEleveRepository
            {
                Eleves = [new EleveApiDto(Guid.NewGuid(), "M-0003", "Fatima", "Souley", Guid.NewGuid(), true)],
            };
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepositoryAucunInactif(), new FakeInscriptionRepository(), new FauxServiceFicheEleve());
            var ligne = vm.Lignes.Single();

            // Sans motif possible, la modale ne s'ouvre même pas : l'échec est annoncé directement, avec ce qu'il faut faire.
            await vm.ArchiverCommand.ExecuteAsync(ligne);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.False(repoEleves.ChangerStatutAppele);
            Assert.Equal(
                "Fatima Souley n'a pas pu être archivé : aucun statut inactif n'est configuré. Ajoutez-en un dans Paramètres > Académique > Statuts des élèves.",
                vm.MessageEchec);
            Assert.True(vm.EstPret);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            SessionUtilisateur.Fermer();
        }
    }


    /// <summary>Boutons masqués sans le droit (2026-10-28) : le serveur refuse ces écritures à la synchronisation, et le service local au
    /// moment d'agir ; les proposer à un compte qui ne peut pas les faire n'apportait qu'un refus.</summary>
    [Fact]
    public void Nouvel_eleve_importer_et_inscrire_ne_sont_proposes_qu_avec_leur_droit()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var sans = new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository(), new FauxServiceFicheEleve());
            Assert.False(sans.PeutCreerEleve);
            Assert.False(sans.PeutInscrire);
            Assert.False(sans.PeutImporterPhotos);

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.EleveCreer, CodesPermission.InscriptionCreer]);
            var avec = new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository(), new FauxServiceFicheEleve());
            Assert.True(avec.PeutCreerEleve);
            Assert.True(avec.PeutInscrire);
            Assert.True(avec.PeutImporterPhotos);

            // Les photos se déposent aussi sur la fiche d'un élève existant : eleve.modifier suffit.
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.EleveModifier]);
            Assert.True(new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository(), new FauxServiceFicheEleve()).PeutImporterPhotos);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
