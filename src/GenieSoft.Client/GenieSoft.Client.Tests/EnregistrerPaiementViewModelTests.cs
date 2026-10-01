using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la modale "Enregistrer un paiement" (2026-09-20), qui remplace
/// #modal-paiement (purement visuel dans la maquette d'origine).
/// </summary>
public class EnregistrerPaiementViewModelTests
{
    private static readonly Guid IdEleveAvecEcheancier = Guid.NewGuid();
    private static readonly Guid IdEleveSansEcheancier = Guid.NewGuid();
    private static readonly Guid IdTypeFrais = Guid.NewGuid();
    private static readonly Guid IdPeriodeFrais = Guid.NewGuid();
    private static readonly Guid IdEcheancier = Guid.NewGuid();

    private static readonly EleveApiDto EleveAvecEcheancier = new(IdEleveAvecEcheancier, "NE-0001", "Aïcha", "Moussa", Guid.NewGuid(), true);
    private static readonly EleveApiDto EleveSansEcheancier = new(IdEleveSansEcheancier, "NE-0002", "Boubacar", "Issa", Guid.NewGuid(), true);

    private static readonly ModePaiementApiDto ModeEspeces = new(Guid.NewGuid(), "ESPECES", "Espèces", true, null);

    private sealed class FakeModePaiementRepository : IModePaiementRepository
    {
        public List<CreerModePaiementApiRequest> Creations { get; } = [];
        public Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ModePaiementApiDto>>([ModeEspeces]);
        public Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct)
        {
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }
    }

    private sealed class FakePaiementRepository : IPaiementRepository
    {
        public CreerPaiementApiRequest? DernierPaiement { get; private set; }
        public Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PaiementApiDto>>([]);
        public Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct)
        {
            DernierPaiement = requete;
            return Task.FromResult(Guid.NewGuid());
        }
    }

    private static EnregistrerPaiementViewModel CreerViewModel(EleveApiDto? eleveInitial, FakePaiementRepository paiements, out FakeModePaiementRepository modes)
    {
        modes = new FakeModePaiementRepository();
        var echeancier = new EcheancierApiDto(IdEcheancier, IdEleveAvecEcheancier, IdTypeFrais, IdPeriodeFrais, 60000m, null, 20000m, 40000m, StatutEcheancierApi.Actif);
        var nomsType = new Dictionary<Guid, string> { [IdTypeFrais] = "Scolarité" };
        var libellesPeriode = new Dictionary<Guid, string> { [IdPeriodeFrais] = "Trimestre 1" };

        return new EnregistrerPaiementViewModel(
            eleveInitial, [EleveAvecEcheancier, EleveSansEcheancier], [echeancier], nomsType, libellesPeriode,
            [ModeEspeces], nombreRecusExistants: 4, modes, paiements);
    }

    [Fact]
    public void SelectionnerEcheancier_prefixe_le_numero_de_recu_et_le_montant_par_defaut()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);

        Assert.StartsWith("REC-", vm.NumeroRecu);
        Assert.EndsWith("000005", vm.NumeroRecu);
        Assert.NotNull(vm.EcheancierSelectionne);
        Assert.Equal(40000m, vm.Montant);
        Assert.False(vm.AucunEcheancier);
        Assert.Equal("Reste à payer sur cet échéancier : 40 000 FCFA", vm.TexteSoldeEcheancierSelectionne);
    }

    /// <summary>Corrige un bug signalé par l'utilisateur (2026-10-01) : le
    /// solde restant de l'échéancier n'était visible que noyé dans le
    /// libellé du menu déroulant, jamais en texte clair — incohérence avec
    /// le reçu d'un paiement (RecuView.axaml, "Solde restant sur l'année
    /// scolaire", affiché en gras et bien visible).</summary>
    [Fact]
    public void ChangerEleve_vers_un_eleve_sans_echeancier_vide_le_texte_de_solde()
    {
        // Part explicitement d'un élève AVEC échéancier (pas null) : la
        // revue de 0731678 a releve que partir de null ne prouve rien (le
        // setter CommunityToolkit no-op sur null -> null, donc
        // OnEcheancierSelectionneChanged ne se declenche jamais) -- ce
        // depart exerce reellement le chemin de nettoyage de Montant/
        // TexteSoldeEcheancierSelectionne quand on bascule vers un eleve
        // sans rien a payer.
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);
        Assert.Equal(40000m, vm.Montant);
        Assert.NotEqual(string.Empty, vm.TexteSoldeEcheancierSelectionne);

        vm.EleveSelectionne = EleveSansEcheancier;

        Assert.True(vm.AucunEcheancier);
        Assert.Empty(vm.EcheanciersDisponibles);
        Assert.Null(vm.EcheancierSelectionne);
        Assert.Null(vm.Montant);
        Assert.Equal(string.Empty, vm.TexteSoldeEcheancierSelectionne);
    }

    [Fact]
    public async Task EnregistrerAsync_refuse_un_montant_superieur_au_solde()
    {
        var paiements = new FakePaiementRepository();
        var vm = CreerViewModel(EleveAvecEcheancier, paiements, out _);
        vm.Montant = 999999m;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErreurMontant);
        Assert.Null(paiements.DernierPaiement);
    }

    [Fact]
    public async Task EnregistrerAsync_envoie_le_paiement_avec_les_bonnes_valeurs()
    {
        var paiements = new FakePaiementRepository();
        var vm = CreerViewModel(EleveAvecEcheancier, paiements, out _);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.NotNull(paiements.DernierPaiement);
        Assert.Equal(IdEleveAvecEcheancier, paiements.DernierPaiement!.EleveId);
        Assert.Equal(IdEcheancier, paiements.DernierPaiement.EcheancierId);
        Assert.Equal(40000m, paiements.DernierPaiement.Montant);
        Assert.Equal(ModeEspeces.Id, paiements.DernierPaiement.ModePaiementId);
    }

    [Fact]
    public async Task AjouterModeAsync_cree_le_mode_et_le_selectionne()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out var modes);

        vm.NouveauModeLibelle = "Mobile Money";
        await vm.AjouterModeCommand.ExecuteAsync(null);

        Assert.Single(modes.Creations);
        Assert.Equal("Mobile Money", vm.ModeSelectionne!.Libelle);
    }
}
