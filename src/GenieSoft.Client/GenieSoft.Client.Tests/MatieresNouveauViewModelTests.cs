using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Matieres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la revue d'équipe du 2026-10-05 (RAPPORT.md §53) : même correctif
/// que ModifierMatiereViewModelTests — "Code" n'est plus obligatoire, et la
/// validation devient vivante (bornes 100/30, alignées sur
/// CreerMatiereValidator). Couvre aussi RAPPORT.md §55 : "Annuler" et le
/// maillon "Matières" du fil d'Ariane naviguent réellement vers la liste.
/// </summary>
public class MatieresNouveauViewModelTests
{
    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public CreerMatiereApiRequest? DerniereRequete;

        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
        {
            DerniereRequete = requete;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    [Fact]
    public async Task CreerSansCodeReussitEtEnvoieNullALApi()
    {
        var fake = new FakeMatiereRepository();
        var vm = new MatieresNouveauViewModel(fake) { Nom = "Espagnol" };

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Null(vm.CodeErreur);
        Assert.Equal("Espagnol", fake.DerniereRequete?.Nom);
        Assert.Null(fake.DerniereRequete?.Code);
        Assert.Equal("Matière créée avec succès.", vm.StatutFormulaire);
    }

    [Fact]
    public void UnCodeDePlusDe30CaracteresEstRefuseEnVivant()
    {
        var vm = new MatieresNouveauViewModel(new FakeMatiereRepository());

        vm.Code = new string('A', 31);

        Assert.Equal("Le code ne doit pas dépasser 30 caractères.", vm.CodeErreur);
    }

    [Fact]
    public async Task CreerSansNomNAppelleJamaisLApi()
    {
        var fake = new FakeMatiereRepository();
        var vm = new MatieresNouveauViewModel(fake);

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.NomErreur);
        Assert.Null(fake.DerniereRequete);
    }

    [Fact]
    public async Task CreerAvecUnCodeRenseigneLEnvoieTrimme()
    {
        var fake = new FakeMatiereRepository();
        var vm = new MatieresNouveauViewModel(fake) { Nom = "Espagnol", Code = "  ESP  " };

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Equal("ESP", fake.DerniereRequete?.Code);
    }

    [Fact]
    public void AnnulerDemandeLaNavigationVersLaListe()
    {
        var vm = new MatieresNouveauViewModel(new FakeMatiereRepository());
        string? ecranDemande = null;
        vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

        vm.AnnulerCommand.Execute(null);

        Assert.Equal("matieres", ecranDemande);
    }

    [Fact]
    public void RetournerVersListeDemandeLaNavigationVersLaListe()
    {
        var vm = new MatieresNouveauViewModel(new FakeMatiereRepository());
        string? ecranDemande = null;
        vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

        vm.RetournerVersListe();

        Assert.Equal("matieres", ecranDemande);
    }

    [Fact]
    public async Task AnnulerNeNaviguePasPendantLEnvoi()
    {
        var fake = new FakeMatiereRepositoryLente();
        var vm = new MatieresNouveauViewModel(fake) { Nom = "Espagnol" };
        string? ecranDemande = null;
        vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

        var tacheCreer = vm.CreerCommand.ExecuteAsync(null);
        vm.AnnulerCommand.Execute(null);

        Assert.Null(ecranDemande);
        fake.Debloquer();
        await tacheCreer;
    }

    private sealed class FakeMatiereRepositoryLente : IMatiereRepository
    {
        private readonly TaskCompletionSource _tcs = new();

        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => throw new NotSupportedException();

        public async Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
        {
            await _tcs.Task;
            return Guid.NewGuid();
        }

        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();

        public void Debloquer() => _tcs.SetResult();
    }
}
