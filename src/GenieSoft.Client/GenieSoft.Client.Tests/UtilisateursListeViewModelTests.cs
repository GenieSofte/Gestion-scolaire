using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Utilisateurs;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le recâblage du 2026-09-22 : "Voir la fiche" (menu de ligne) navigue
/// désormais réellement vers UtilisateursFicheView, via ContexteFicheUtilisateur
/// — même patron que MatieresListeViewModel/EnseignantsListeViewModel.VoirFiche.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class UtilisateursListeViewModelTests
{
    private sealed class FakeUtilisateurRepository : IUtilisateurRepository
    {
        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<UtilisateurApiDto>>(
                [new UtilisateurApiDto(Guid.NewGuid(), "amadou.souley", "Amadou Souley", true)]);

        public Task<Guid> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static async Task<UtilisateursListeViewModel> CreerViewModelConnecteAsync()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        var vm = new UtilisateursListeViewModel(new FakeUtilisateurRepository());
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
        return vm;
    }

    [Fact]
    public async Task VoirFicheTransmetLaLigneReelleAContexteFicheUtilisateurEtDemandeLaNavigation()
    {
        SessionUtilisateur.Fermer();
        ContexteFicheUtilisateur.Prochain = null;
        try
        {
            var vm = await CreerViewModelConnecteAsync();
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
}
