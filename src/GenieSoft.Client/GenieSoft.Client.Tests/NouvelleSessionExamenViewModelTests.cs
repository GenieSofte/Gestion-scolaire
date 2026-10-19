using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre la modale "Créer la session" (2026-09-21, ExamensView) :
/// le choix des classes reste un geste humain, voir le commentaire de tête
/// du ViewModel — aucune présélection n'est faite ici.</summary>
public class NouvelleSessionExamenViewModelTests
{
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly ClasseApiDto Classe3A = new(Guid.NewGuid(), "3ème A", Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null);
    private static readonly ClasseApiDto Classe3B = new(Guid.NewGuid(), "3ème B", Guid.NewGuid(), null, IdAnnee, 36, CycleApi.College, TypeEnseignementApi.General, null);

    private sealed class FakeSessionExamenRepository : ISessionExamenRepository
    {
        public CreerSessionExamenApiRequest? DerniereRequete { get; private set; }
        public Exception? Echec { get; set; }

        public Task<Guid> CreerSessionExamenAsync(CreerSessionExamenApiRequest requete, CancellationToken ct)
        {
            DerniereRequete = requete;
            if (Echec is not null) throw Echec;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task<IReadOnlyList<SessionExamenApiDto>> ObtenirSessionsExamenAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<CandidatExamenApiDto>> ObtenirCandidatsAsync(Guid sessionId, CancellationToken ct) => throw new NotSupportedException();
        public Task ExporterListeCandidatsAsync(Guid sessionId, CancellationToken ct) => throw new NotSupportedException();
        public Task MarquerCandidatsConvoquesAsync(Guid sessionId, CancellationToken ct) => throw new NotSupportedException();
        public Task EnregistrerResultatCandidatAsync(Guid sessionId, Guid candidatId, ResultatExamenApi resultat, CancellationToken ct) => throw new NotSupportedException();
        public Task AnnulerTransmissionAsync(Guid sessionId, CancellationToken ct) => throw new NotSupportedException();
        public Task AnnulerConvocationAsync(Guid sessionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<int> AjouterClasseAsync(Guid sessionId, Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<NouveauCandidatDetecteApiDto>> ObtenirCandidatsDetectesAsync(Guid sessionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<int> AjouterCandidatsDetectesAsync(Guid sessionId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static NouvelleSessionExamenViewModel CreerViewModel(FakeSessionExamenRepository service) =>
        new(TypeExamenApi.Bepc, "BEPC", IdAnnee, [Classe3A, Classe3B], service);

    [Fact]
    public async Task Creer_refuse_si_aucune_classe_nest_cochee()
    {
        var service = new FakeSessionExamenRepository();
        var vm = CreerViewModel(service);

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Equal("Choisissez au moins une classe.", vm.Erreur);
        Assert.Null(service.DerniereRequete);
    }

    [Fact]
    public async Task Creer_transmet_les_classes_cochees_et_ferme_avec_succes()
    {
        var service = new FakeSessionExamenRepository();
        var vm = CreerViewModel(service);
        vm.Classes.Single(c => c.Nom == "3ème A").EstCochee = true;

        var ferme = false;
        bool? resultat = null;
        // ModalViewModelBase.Rattacher est publique : on l'utilise directement,
        // même patron que si ServiceModal.OuvrirAsync l'appelait.
        vm.Rattacher(r => { ferme = true; resultat = r; });

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.True(ferme);
        Assert.True(resultat);
        Assert.NotNull(service.DerniereRequete);
        Assert.Equal(TypeExamenApi.Bepc, service.DerniereRequete!.Type);
        Assert.Equal(IdAnnee, service.DerniereRequete.AnneeScolaireId);
        Assert.Equal([Classe3A.Id], service.DerniereRequete.ClasseIds);
    }

    [Fact]
    public async Task Creer_affiche_lerreur_du_serveur_en_cas_dechec()
    {
        var service = new FakeSessionExamenRepository { Echec = new AppelApiEchoueException("Année scolaire introuvable.") };
        var vm = CreerViewModel(service);
        vm.Classes[0].EstCochee = true;

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Equal("Impossible de créer la session : Année scolaire introuvable.", vm.MessageErreur);
    }

    /// <summary>Validation vivante (audit §59) : l'erreur disparaît dès
    /// qu'on coche une classe, sans attendre un nouveau clic sur "Créer".</summary>
    [Fact]
    public async Task Erreur_disparait_en_direct_quand_une_classe_est_cochee_apres_une_tentative_echouee()
    {
        var vm = CreerViewModel(new FakeSessionExamenRepository());
        await vm.CreerCommand.ExecuteAsync(null);
        Assert.NotNull(vm.Erreur);

        vm.Classes[0].EstCochee = true;

        Assert.Null(vm.Erreur);
    }

    /// <summary>Le bouton "Créer la session" doit être réellement désactivé
    /// tant qu'aucune classe n'est cochée, pas seulement pendant l'appel
    /// réseau (audit §59).</summary>
    [Fact]
    public void CreerCommand_est_desactivee_tant_quaucune_classe_nest_cochee()
    {
        var vm = CreerViewModel(new FakeSessionExamenRepository());

        Assert.False(vm.CreerCommand.CanExecute(null));

        vm.Classes[0].EstCochee = true;

        Assert.True(vm.CreerCommand.CanExecute(null));
    }

    [Fact]
    public async Task Creer_catche_une_DomainException_avec_un_message_personnalise()
    {
        var service = new FakeSessionExamenRepository { Echec = new GenieSoft.Domain.Exceptions.DomainException("Classe introuvable.") };
        var vm = CreerViewModel(service);
        vm.Classes[0].EstCochee = true;

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Equal("Impossible de créer la session : Classe introuvable.", vm.MessageErreur);
    }

    [Fact]
    public void Annuler_ferme_avec_false()
    {
        var vm = CreerViewModel(new FakeSessionExamenRepository());
        bool? resultat = true;
        vm.Rattacher(r => resultat = r);

        vm.AnnulerCommand.Execute(null);

        Assert.False(resultat);
    }
}
