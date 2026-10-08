using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ParametresSecuriteViewModel, extrait de ParametresViewModel le
/// 2026-09-28 (découpage progressif, voir RAPPORT.md) — mêmes cas que
/// l'ancien ParametresViewModelTests, ViewModel testé directement plutôt
/// qu'à travers la coquille.
/// </summary>
public class ParametresSecuriteViewModelTests
{
    private sealed class FakeUtilisateurRepository : IUtilisateurRepository
    {
        public ChangerMotDePasseApiRequest? DerniereDemande { get; private set; }
        public Exception? Echec { get; set; }

        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();
        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();

        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
        {
            DerniereDemande = requete;
            if (Echec is not null) throw Echec;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAppareilRepository : IAppareilRepository
    {
        public Task<IReadOnlyList<AppareilApiDto>> ObtenirAppareilsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AppareilApiDto>>([new AppareilApiDto(Guid.NewGuid(), "Tablette Secrétariat", "Android", DateTime.UtcNow)]);
    }

    private static (ParametresSecuriteViewModel vm, FakeUtilisateurRepository utilisateurs) CreerViewModel()
    {
        var utilisateurs = new FakeUtilisateurRepository();
        var vm = new ParametresSecuriteViewModel(utilisateurs, new FakeAppareilRepository());
        return (vm, utilisateurs);
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(10);
    }

    [Fact]
    public async Task ChangerMotDePasseAsync_refuse_un_mot_de_passe_trop_court()
    {
        var (vm, utilisateurs) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.MotDePasseActuel = "ancien-mdp";
        vm.NouveauMotDePasse = "court";
        vm.ConfirmationNouveauMotDePasse = "court";

        await vm.ChangerMotDePasseCommand.ExecuteAsync(null);

        Assert.Equal("Le nouveau mot de passe doit contenir au moins 12 caractères.", vm.NouveauMotDePasseErreur);
        Assert.Null(utilisateurs.DerniereDemande);
    }

    [Fact]
    public async Task ChangerMotDePasseAsync_reussit_et_vide_les_champs()
    {
        var (vm, utilisateurs) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.MotDePasseActuel = "ancien-mdp";
        vm.NouveauMotDePasse = "NouveauMotDePasseSolide123!";
        vm.ConfirmationNouveauMotDePasse = "NouveauMotDePasseSolide123!";

        await vm.ChangerMotDePasseCommand.ExecuteAsync(null);

        Assert.NotNull(utilisateurs.DerniereDemande);
        Assert.Equal("Mot de passe mis à jour.", vm.MessageSuccesMotDePasse);
        Assert.Null(vm.ErreurMotDePasse);
        Assert.Equal(string.Empty, vm.MotDePasseActuel);
        Assert.Equal(string.Empty, vm.NouveauMotDePasse);
    }

    /// <summary>RAPPORT.md §75 : l'implémentation réellement branchée en DI
    /// (ServiceUtilisateursLocal) lève une DomainException quand le mot de
    /// passe actuel est incorrect — avant ce correctif, aucun catch de
    /// ChangerMotDePasseAsync ne l'interceptait et l'utilisateur ne voyait
    /// strictement aucun message.</summary>
    [Fact]
    public async Task ChangerMotDePasseAsync_affiche_le_message_si_le_mot_de_passe_actuel_est_incorrect()
    {
        var (vm, utilisateurs) = CreerViewModel();
        await AttendreAsync(() => true);
        utilisateurs.Echec = new DomainException("Le mot de passe actuel est incorrect.");
        vm.MotDePasseActuel = "mauvais-mdp";
        vm.NouveauMotDePasse = "NouveauMotDePasseSolide123!";
        vm.ConfirmationNouveauMotDePasse = "NouveauMotDePasseSolide123!";

        await vm.ChangerMotDePasseCommand.ExecuteAsync(null);

        Assert.Equal("Le mot de passe actuel est incorrect.", vm.ErreurMotDePasse);
        Assert.Null(vm.MessageSuccesMotDePasse);
        Assert.False(vm.EstEnCoursChangementMotDePasse);
    }

    [Fact]
    public async Task Constructeur_charge_les_postes_synchronises()
    {
        var (vm, _) = CreerViewModel();
        await AttendreAsync(() => vm.PostesSynchronises.Count > 0);

        Assert.Single(vm.PostesSynchronises);
        Assert.Equal("Tablette Secrétariat", vm.PostesSynchronises[0].NomAppareil);
    }
}
