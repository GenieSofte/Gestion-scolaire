using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la modale "Enregistrer une dépense" — audit équipe pluridisciplinaire dédié à
/// l'interface principale du module Finances (RAPPORT.md) : jusqu'ici, aucune dépense (facture
/// d'eau, d'électricité, travaux…) ne pouvait être tracée dans ce module. Même gabarit et mêmes
/// garde-fous qu'EnregistrerPaiementViewModelTests.
/// </summary>
public class EnregistrerDepenseViewModelTests
{
    private static readonly CategorieDepenseApiDto CategorieEau = new(Guid.NewGuid(), "Eau", false, Guid.NewGuid());
    private static readonly ModePaiementApiDto ModeEspeces = new(Guid.NewGuid(), "ESPECES", "Espèces", true, null);

    private sealed class FakeCategorieDepenseRepository : ICategorieDepenseRepository
    {
        public List<CreerCategorieDepenseApiRequest> Creations { get; } = [];
        public Guid? DernierIdArchive { get; private set; }
        public Exception? EchecCreation { get; set; }
        public Task<IReadOnlyList<CategorieDepenseApiDto>> ObtenirCategoriesDepenseAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<CategorieDepenseApiDto>>([CategorieEau]);
        public Task<Guid> CreerCategorieDepenseAsync(CreerCategorieDepenseApiRequest requete, CancellationToken ct)
        {
            if (EchecCreation is not null) throw EchecCreation;
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }
        public Task ArchiverCategorieDepenseAsync(Guid id, CancellationToken ct)
        {
            DernierIdArchive = id;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeDepenseRepository : IDepenseRepository
    {
        public CreerDepenseApiRequest? DerniereDepense { get; private set; }
        public Exception? EchecCreation { get; set; }
        public Task<IReadOnlyList<DepenseApiDto>> ObtenirDepensesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<DepenseApiDto>>([]);
        public Task<Guid> CreerDepenseAsync(CreerDepenseApiRequest requete, CancellationToken ct)
        {
            if (EchecCreation is not null) throw EchecCreation;
            DerniereDepense = requete;
            return Task.FromResult(Guid.NewGuid());
        }
        public Task AnnulerDepenseAsync(Guid id, string motifAnnulation, CancellationToken ct) => throw new NotSupportedException();
    }

    private static EnregistrerDepenseViewModel CreerViewModel(FakeDepenseRepository depenses, out FakeCategorieDepenseRepository categories)
    {
        categories = new FakeCategorieDepenseRepository();
        return new EnregistrerDepenseViewModel([CategorieEau], [ModeEspeces], categories, depenses);
    }

    [Fact]
    public void Constructeur_preselectionne_la_premiere_categorie_et_le_premier_mode()
    {
        var vm = CreerViewModel(new FakeDepenseRepository(), out _);

        Assert.Equal(CategorieEau, vm.CategorieSelectionnee);
        Assert.Equal(ModeEspeces, vm.ModeSelectionne);
    }

    [Fact]
    public async Task EnregistrerAsync_refuse_un_fournisseur_vide()
    {
        var vm = CreerViewModel(new FakeDepenseRepository(), out _);
        vm.Montant = 1000m;
        vm.DateDepense = DateTimeOffset.Now;
        vm.Fournisseur = "   ";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Le fournisseur ou bénéficiaire est obligatoire.", vm.ErreurFournisseur);
    }

    [Fact]
    public async Task EnregistrerAsync_cree_la_depense_avec_les_champs_attendus()
    {
        var depenses = new FakeDepenseRepository();
        var vm = CreerViewModel(depenses, out _);
        vm.Montant = 15000m;
        vm.DateDepense = DateTimeOffset.Now;
        vm.Fournisseur = "SONABEL";
        vm.ReferenceFacture = "FAC-2026-0458";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.NotNull(depenses.DerniereDepense);
        Assert.Equal("SONABEL", depenses.DerniereDepense!.Fournisseur);
        Assert.Equal(15000m, depenses.DerniereDepense.Montant);
        Assert.Equal(CategorieEau.Id, depenses.DerniereDepense.CategorieDepenseId);
    }

    [Fact]
    public async Task EnregistrerAsync_catche_DomainException()
    {
        var depenses = new FakeDepenseRepository { EchecCreation = new DomainException("« Eau » a été archivée et ne peut plus être utilisée pour une nouvelle dépense.") };
        var vm = CreerViewModel(depenses, out _);
        vm.Montant = 1000m;
        vm.DateDepense = DateTimeOffset.Now;
        vm.Fournisseur = "SONABEL";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("« Eau » a été archivée et ne peut plus être utilisée pour une nouvelle dépense.", vm.MessageErreur);
    }

    /// <summary>Confirmation d'archivage INLINE, jamais une deuxième modale (2026-10-07,
    /// correctif) — voir la remarque de tête d'EnregistrerDepenseViewModel.DemandeConfirmationArchiverCategorie.</summary>
    [Fact]
    public async Task ArchiverCategorieAsync_retire_la_categorie_de_la_liste_apres_confirmation()
    {
        var vm = CreerViewModel(new FakeDepenseRepository(), out var categories);

        vm.ArchiverCategorieCommand.Execute(null);
        Assert.True(vm.DemandeConfirmationArchiverCategorie);

        await vm.ConfirmerArchiverCategorieCommand.ExecuteAsync(null);

        Assert.Equal(CategorieEau.Id, categories.DernierIdArchive);
        Assert.DoesNotContain(CategorieEau, vm.CategoriesDisponibles);
        Assert.False(vm.DemandeConfirmationArchiverCategorie);
    }

    [Fact]
    public void ArchiverCategorieCommand_est_desactive_pour_une_categorie_systeme()
    {
        var categorieSysteme = new CategorieDepenseApiDto(Guid.NewGuid(), "Eau", true, null);
        var vm = new EnregistrerDepenseViewModel([categorieSysteme], [ModeEspeces], new FakeCategorieDepenseRepository(), new FakeDepenseRepository());

        Assert.False(vm.ArchiverCategorieCommand.CanExecute(null));
    }

    /// <summary>Spec 2026-11-03 : un salaire ne passe que par « Payer » (onglet Salaires), qui garantit l'enseignant et le mois.</summary>
    [Fact]
    public void La_categorie_des_salaires_n_est_pas_proposee()
    {
        var salaires = new CategorieDepenseApiDto(
            GenieSoft.Domain.Entities.CategorieDepense.IdSalairesEnseignants, GenieSoft.Domain.Entities.CategorieDepense.NomSalairesEnseignants, Systeme: true, EtablissementId: null);

        var vm = new EnregistrerDepenseViewModel([salaires, CategorieEau], [ModeEspeces], new FakeCategorieDepenseRepository(), new FakeDepenseRepository());

        Assert.DoesNotContain(vm.CategoriesDisponibles, c => c.Id == GenieSoft.Domain.Entities.CategorieDepense.IdSalairesEnseignants);
        Assert.Equal(CategorieEau.Id, vm.CategorieSelectionnee?.Id);
    }

    [Theory]
    [InlineData("Salaires des enseignants")]
    [InlineData("  salaires   DES enseignants ")]
    public async Task Une_categorie_ne_peut_pas_reprendre_le_nom_de_la_categorie_des_salaires(string nom)
    {
        var vm = CreerViewModel(new FakeDepenseRepository(), out _);
        vm.NouvelleCategorieNom = nom;

        await vm.AjouterCategorieCommand.ExecuteAsync(null);

        Assert.Equal("« Salaires des enseignants » est réservé aux salaires, payés depuis l'onglet Salaires. Choisissez un autre nom.", vm.ErreurCategorie);
        Assert.DoesNotContain(vm.CategoriesDisponibles, c => c.Nom.Trim().ToUpperInvariant().Contains("SALAIRES"));
    }
}
