using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Utilisateurs;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le recâblage du 2026-09-22 ("Voir la fiche" navigue réellement),
/// la réécriture du 2026-10-06 (RAPPORT.md §62 : recherche/filtre/tri/export
/// réels), et l'audit dédié du même jour (filtre 3 positions, pagination,
/// "Réessayer", réinitialisation de mot de passe et désactivation depuis la
/// liste, garde-fou anti-auto-verrouillage).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class UtilisateursListeViewModelTests
{
    private static readonly Guid IdActif1 = Guid.NewGuid();
    private static readonly Guid IdActif2 = Guid.NewGuid();
    private static readonly Guid IdInactif = Guid.NewGuid();

    private sealed class FakeUtilisateurRepository(IReadOnlyList<UtilisateurApiDto>? utilisateurs = null) : IUtilisateurRepository
    {
        public Exception? EchecChargement { get; set; }
        public Guid? DernierIdDesactive { get; private set; }
        public bool? DernierStatutApplique { get; private set; }
        public string MotDePasseARenvoyer { get; set; } = "Temp123!xyz";

        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct)
        {
            if (EchecChargement is not null) return Task.FromException<IReadOnlyList<UtilisateurApiDto>>(EchecChargement);
            return Task.FromResult(utilisateurs ?? [new UtilisateurApiDto(Guid.NewGuid(), "amadou.souley", "Amadou Souley", true, null, null, null, 0, null, null, null)]);
        }

        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct) => Task.FromResult(MotDePasseARenvoyer);

        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct)
        {
            DernierIdDesactive = utilisateurId;
            DernierStatutApplique = actif;
            return Task.CompletedTask;
        }

        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static async Task<(UtilisateursListeViewModel Vm, FakeUtilisateurRepository Fake)> CreerViewModelConnecteAsync(
        IReadOnlyList<UtilisateurApiDto>? utilisateurs = null, Guid? idConnecte = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", idConnecte ?? Guid.NewGuid(), "Test", [CodesPermission.UtilisateurConsulter]);
        var fake = new FakeUtilisateurRepository(utilisateurs);
        var vm = new UtilisateursListeViewModel(fake);
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
        return (vm, fake);
    }

    private static List<UtilisateurApiDto> JeuDeDonneesMixte() =>
    [
        new(IdActif1, "a.diallo", "Awa Diallo", true, "+227 90000001", "a.diallo@ecole.ne", null, 0, null, null, null),
        new(IdActif2, "b.moussa", "Boubacar Moussa", true, null, null, null, 0, null, null, null),
        new(IdInactif, "c.sankara", "Clarisse Sankara", false, null, null, null, 0, null, null, null),
    ];

    [Fact]
    public async Task VoirFicheTransmetLaLigneReelleAContexteFicheUtilisateurEtDemandeLaNavigation()
    {
        SessionUtilisateur.Fermer();
        ContexteFicheUtilisateur.Prochain = null;
        try
        {
            var (vm, _) = await CreerViewModelConnecteAsync();
            var ligne = Assert.Single(vm.Lignes);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirFicheCommand.Execute(ligne);

            Assert.Same(ligne, ContexteFicheUtilisateur.Prochain);
            Assert.Equal("utilisateurs-fiche", ecranDemande);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheUtilisateur.Prochain = null;
        }
    }

    [Fact]
    public async Task FiltreStatutParDefautNAfficheQueLesComptesActifs()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (vm, _) = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());

            Assert.Equal(3, vm.Lignes.Count);
            Assert.Equal(2, vm.LignesAffichees.Count);
            Assert.DoesNotContain(vm.LignesAffichees, l => l.Id == IdInactif);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task FiltreInactifsNAfficheQueLesComptesInactifs()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (vm, _) = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());

            vm.FiltreStatut = FiltreStatutUtilisateur.Inactifs;

            Assert.Equal(1, vm.LignesAffichees.Count);
            Assert.Equal(IdInactif, vm.LignesAffichees[0].Id);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task FiltreTousAfficheLesComptesActifsEtInactifs()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (vm, _) = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());

            vm.FiltreStatut = FiltreStatutUtilisateur.Tous;

            Assert.Equal(3, vm.LignesAffichees.Count);
            Assert.Contains(vm.LignesAffichees, l => l.Id == IdInactif);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task RechercheFiltreAussiParTelephoneOuEmail()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (vm, _) = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());
            vm.FiltreStatut = FiltreStatutUtilisateur.Tous;

            vm.TermeRecherche = "a.diallo@ecole.ne";

            Assert.Equal(1, vm.LignesAffichees.Count);
            Assert.Equal(IdActif1, vm.LignesAffichees[0].Id);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task PaginationLimiteA20LignesParPage()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var donnees = Enumerable.Range(0, 25)
                .Select(i => new UtilisateurApiDto(Guid.NewGuid(), $"u{i}", $"Utilisateur {i:D2}", true, null, null, null, 0, null, null, null))
                .ToList();
            var (vm, _) = await CreerViewModelConnecteAsync(donnees);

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

    [Fact]
    public async Task EchecDeChargementExposeUneErreurEtReessayerRecharge()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.UtilisateurConsulter]);
            var fake = new FakeUtilisateurRepository { EchecChargement = new AppelApiEchoueException("Session expirée.") };
            var vm = new UtilisateursListeViewModel(fake);
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.True(vm.AErreur);
            Assert.Equal("Session expirée.", vm.ErreurChargement);

            fake.EchecChargement = null;
            await vm.ReessayerCommand.ExecuteAsync(null);

            Assert.False(vm.AErreur);
            Assert.True(vm.EstPret);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task BasculerActifSurSonProprePompteEstRefuseSansAppelerLeService()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var donnees = JeuDeDonneesMixte();
            var (vm, fake) = await CreerViewModelConnecteAsync(donnees, idConnecte: IdActif1);
            vm.FiltreStatut = FiltreStatutUtilisateur.Tous;
            var ligneConnecte = vm.Lignes.Single(l => l.Id == IdActif1);
            Assert.True(ligneConnecte.EstCompteConnecte);
            Assert.False(ligneConnecte.PeutDesactiver);

            await vm.BasculerActifCommand.ExecuteAsync(ligneConnecte);

            Assert.Null(fake.DernierIdDesactive);
            Assert.Equal("Vous ne pouvez pas désactiver votre propre compte.", vm.MessageErreurAction);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConstruireExportCsvNExporteQueLaSelection()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (vm, _) = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());
            vm.FiltreStatut = FiltreStatutUtilisateur.Tous;
            vm.Lignes.Single(l => l.Id == IdActif1).EstSelectionne = true;

            var (nomFichier, contenu) = vm.ConstruireExportCsv();
            var texte = System.Text.Encoding.UTF8.GetString(contenu);

            Assert.EndsWith(".csv", nomFichier);
            Assert.Contains("Awa Diallo", texte);
            Assert.DoesNotContain("Boubacar Moussa", texte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task BasculerTriInverseLOrdreAlphabetique()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (vm, _) = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());
            var premierCroissant = vm.LignesAffichees[0].Nom;

            vm.BasculerTriCommand.Execute(null);

            Assert.NotEqual(premierCroissant, vm.LignesAffichees[0].Nom);
            Assert.Equal(vm.LignesAffichees.OrderByDescending(l => l.Nom, StringComparer.OrdinalIgnoreCase).Select(l => l.Nom), vm.LignesAffichees.Select(l => l.Nom));
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    private sealed class RepositoryInterdit : IUtilisateurRepository
    {
        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) =>
            throw new InvalidOperationException("Ne doit jamais être appelé sans permission.");
        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();
        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();
    }

    [AvaloniaFact]
    public void Sans_permission_utilisateur_le_chargement_est_refuse_sans_appeler_le_service()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = new UtilisateursListeViewModel(new RepositoryInterdit());

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.ErreurChargement);
            Assert.False(vm.EstChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new UtilisateursListeViewModel();

        Assert.NotNull(vm);
    }

    /// <summary>Boutons d'écriture masqués sans le droit du service local (2026-10-30) : un compte qui consulte ne voit pas ce qu'il ne peut pas faire.</summary>
    [Fact]
    public void Reinitialiser_un_mot_de_passe_est_masque_sans_le_droit()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new UtilisateursListeViewModel(new FakeUtilisateurRepository());
            Assert.False(vm.PeutModifierCompte);

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.UtilisateurModifier]);
            vm = new UtilisateursListeViewModel(new FakeUtilisateurRepository());
            Assert.True(vm.PeutModifierCompte);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
