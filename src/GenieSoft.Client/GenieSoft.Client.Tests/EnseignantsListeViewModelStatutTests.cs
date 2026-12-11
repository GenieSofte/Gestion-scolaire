using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Archiver / Réactiver depuis la LISTE des enseignants (RAPPORT.md §108) : la même implémentation que la Fiche Enseignant — droit, constats annoncés, message de succès ou d'échec propre,
/// et un échec qui ne remplace plus la liste entière par « Impossible de charger les enseignants ».</summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsListeViewModelStatutTests
{
    private static readonly string[] DroitsStatut = [CodesPermission.EnseignantDesactiver];

    /// <summary>Un dépôt qui garde l'état : un changement de statut est visible à la relecture de la liste.</summary>
    private sealed class DepotEnseignants : IEnseignantRepository
    {
        public List<EnseignantApiDto> Enseignants { get; } = [];
        public Exception? EchecChangement { get; set; }
        public List<(Guid Id, bool Actif)> Changements { get; } = [];

        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(Enseignants.ToList());
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
        {
            if (EchecChangement is not null) throw EchecChangement;
            Changements.Add((enseignantId, actif));
            var index = Enseignants.FindIndex(e => e.Id == enseignantId);
            Enseignants[index] = Enseignants[index] with { Actif = actif };
            return Task.CompletedTask;
        }
    }

    private static (EnseignantsListeViewModel Vm, DepotEnseignants Depot, FauxServiceFicheEnseignant Fiche, EnseignantLigne Ligne) Creer(string[] permissions, bool actif = true)
    {
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions);
        var depot = new DepotEnseignants();
        var dto = new EnseignantApiDto(Guid.NewGuid(), "Zeinabou", "Moussa", Guid.NewGuid(), actif, "ENS-0042", "Féminin", "+227 90 11 22 33", "Licence", "Mathématiques");
        depot.Enseignants.Add(dto);
        var fiche = new FauxServiceFicheEnseignant { Annees = [FicheEnseignantFabrique.AnneeEnCours] };
        var vm = new EnseignantsListeViewModel(depot, new FauxStatutEnseignantRepositoryFiche(), fiche);
        var ligne = vm.Lignes.Single();
        return (vm, depot, fiche, ligne);
    }

    private static void FermerModalesRestantes()
    {
        if (ServiceModal.Instance.ModalActif is ArchiverEnseignantViewModel archiver) archiver.AnnulerCommand.Execute(null);
    }

    [Fact]
    public void Les_actions_sont_gardees_par_leur_droit_mais_la_liste_reste_consultable()
    {
        try
        {
            var (sans, _, _, _) = Creer([]);
            Assert.False(sans.PeutCreer);
            Assert.False(sans.PeutModifier);
            Assert.False(sans.PeutChangerStatut);
            Assert.Single(sans.LignesAffichees);

            var (avec, _, _, _) = Creer([CodesPermission.EnseignantCreer, CodesPermission.EnseignantModifier, CodesPermission.EnseignantDesactiver]);
            Assert.True(avec.PeutCreer);
            Assert.True(avec.PeutModifier);
            Assert.True(avec.PeutChangerStatut);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Archiver_ouvre_la_modale_avec_les_constats_puis_recharge_la_liste_et_annonce_le_succes()
    {
        try
        {
            var (vm, depot, fiche, ligne) = Creer(DroitsStatut);
            fiche.Signaux = new SignauxEnseignant(1, 4, 0, []);

            var tache = vm.BasculerActifCommand.ExecuteAsync(ligne);
            var modale = Assert.IsType<ArchiverEnseignantViewModel>(ServiceModal.Instance.ModalActif);
            Assert.Equal("Archiver Zeinabou Moussa", modale.Titre);
            Assert.Equal(
            [
                "Titulaire de 1 classe (2026-2027) : pensez à désigner un autre titulaire.",
                "4 créneaux dans l'emploi du temps (2026-2027) : ils restent à réaffecter.",
            ], modale.Constats);

            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal((ligne.Id, false), Assert.Single(depot.Changements));
            Assert.Equal("Le dossier de Zeinabou Moussa a été archivé. Il reste consultable et peut être réactivé à tout moment.", vm.MessageConfirmation);
            Assert.Null(vm.MessageEchec);
            Assert.False(vm.LignesAffichees.Single().Actif);
        }
        finally { FermerModalesRestantes(); SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Annuler_dans_la_notification_reactive_l_enseignant_sans_nouvelle_confirmation()
    {
        try
        {
            var (vm, depot, _, ligne) = Creer(DroitsStatut);
            ServiceNotifications.Instance.Actives.Clear();

            var tache = vm.BasculerActifCommand.ExecuteAsync(ligne);
            await Assert.IsType<ArchiverEnseignantViewModel>(ServiceModal.Instance.ModalActif).ConfirmerCommand.ExecuteAsync(null);
            await tache;

            var notification = Assert.Single(ServiceNotifications.Instance.Actives);
            Assert.True(notification.PeutAnnuler);
            await notification.AnnulerCommand.ExecuteAsync(null);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal((ligne.Id, true), depot.Changements.Last());
            Assert.True(vm.LignesAffichees.Single().Actif);
        }
        finally { FermerModalesRestantes(); ServiceNotifications.Instance.Actives.Clear(); SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Annuler_ne_change_rien_et_n_annonce_rien()
    {
        try
        {
            var (vm, depot, _, ligne) = Creer(DroitsStatut);

            var tache = vm.BasculerActifCommand.ExecuteAsync(ligne);
            Assert.IsType<ArchiverEnseignantViewModel>(ServiceModal.Instance.ModalActif).AnnulerCommand.Execute(null);
            await tache;

            Assert.Empty(depot.Changements);
            Assert.Null(vm.MessageConfirmation);
            Assert.Null(vm.MessageEchec);
        }
        finally { FermerModalesRestantes(); SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Sans_le_droit_l_archivage_est_refuse_par_un_message_sans_modale_et_sans_toucher_a_la_liste()
    {
        try
        {
            var (vm, depot, _, ligne) = Creer([]);

            await vm.BasculerActifCommand.ExecuteAsync(ligne);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal("Vous n'avez pas le droit d'archiver un enseignant. Demandez à un administrateur de le faire.", vm.MessageEchec);
            Assert.Empty(depot.Changements);
            Assert.False(vm.AErreur);
            Assert.True(vm.EstPret);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Reactiver_se_fait_sans_modale_avec_un_message_de_succes()
    {
        try
        {
            var (vm, depot, _, ligne) = Creer(DroitsStatut, actif: false);

            await vm.BasculerActifCommand.ExecuteAsync(ligne);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal((ligne.Id, true), Assert.Single(depot.Changements));
            Assert.Equal("Le dossier de Zeinabou Moussa est de nouveau actif.", vm.MessageConfirmation);
            Assert.True(vm.LignesAffichees.Single().Actif);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Avant, une réactivation ratée passait par le canal « erreur de chargement » : toute la liste était remplacée par « Impossible de charger les enseignants ».</summary>
    [Fact]
    public async Task Un_echec_de_reactivation_a_son_propre_message_et_laisse_la_liste_affichee()
    {
        try
        {
            var (vm, depot, _, ligne) = Creer(DroitsStatut, actif: false);
            depot.EchecChangement = new InvalidOperationException("SQLite Error 5: 'database is locked'");

            await vm.BasculerActifCommand.ExecuteAsync(ligne);

            Assert.Equal("La réactivation de Zeinabou Moussa n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.", vm.MessageEchec);
            Assert.DoesNotContain("SQLite", vm.MessageEchec);
            Assert.Null(vm.MessageConfirmation);
            Assert.False(vm.AErreur);
            Assert.True(vm.EstPret);
            Assert.Single(vm.LignesAffichees);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Modifier_sans_le_droit_est_refuse_sans_ouvrir_la_modale()
    {
        try
        {
            var (vm, _, _, ligne) = Creer([]);

            await vm.ModifierEnseignantCommand.ExecuteAsync(ligne);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal("Vous n'avez pas le droit de modifier un enseignant. Demandez à un administrateur de le faire.", vm.MessageEchec);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
