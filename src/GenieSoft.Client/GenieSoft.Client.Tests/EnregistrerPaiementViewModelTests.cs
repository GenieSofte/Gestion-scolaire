using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la modale "Enregistrer un paiement" (2026-09-20), qui remplace
/// #modal-paiement (purement visuel dans la maquette d'origine).
///
/// Audit équipe pluridisciplinaire dédié (2026-10-07, RAPPORT.md) : numéro de reçu généré par
/// horodatage+aléatoire (plus de compteur naïf), archivage d'un mode de paiement créé par erreur,
/// catch de DomainException sur "Enregistrer" — [Collection(...)] requis : ArchiverModeAsync
/// passe par ServiceModal.Instance (état statique partagé).
/// </summary>
[Collection("État applicatif statique séquentiel")]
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
        public Guid? DernierIdArchive { get; private set; }
        public Exception? EchecCreation { get; set; }
        public Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ModePaiementApiDto>>([ModeEspeces]);
        public Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct)
        {
            if (EchecCreation is not null) throw EchecCreation;
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }
        public Task ArchiverModePaiementAsync(Guid id, CancellationToken ct)
        {
            DernierIdArchive = id;
            return Task.CompletedTask;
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
            [ModeEspeces], modes, paiements);
    }

    /// <summary>Format unique en ligne/hors ligne (2026-10-07, audit dédié) : REC-{horodatage à la
    /// seconde}-{6 caractères hexadécimaux}, résistant aux collisions sans compteur partagé.</summary>
    private static readonly Regex FormatNumeroRecu = new(@"^REC-\d{14}-[0-9A-F]{6}$");

    [Fact]
    public void SelectionnerEcheancier_genere_un_numero_de_recu_au_format_attendu_et_le_montant_par_defaut()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);

        Assert.Matches(FormatNumeroRecu, vm.NumeroRecu);
        Assert.NotNull(vm.EcheancierSelectionne);
        Assert.Equal(40000m, vm.Montant);
        Assert.False(vm.AucunEcheancier);
        Assert.Equal("Reste à payer sur cet échéancier : 40 000 FCFA", vm.TexteSoldeEcheancierSelectionne);
    }

    [Fact]
    public void RegenererNumeroRecuAsync_produit_un_numero_different_au_meme_format()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);
        var premier = vm.NumeroRecu;

        vm.RegenererNumeroRecuCommand.Execute(null);

        Assert.Matches(FormatNumeroRecu, vm.NumeroRecu);
        Assert.NotEqual(premier, vm.NumeroRecu);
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

    [Fact]
    public async Task AjouterModeAsync_refuse_un_doublon_sans_appel_reseau()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out var modes);

        vm.NouveauModeLibelle = "  espèces  ";
        await vm.AjouterModeCommand.ExecuteAsync(null);

        Assert.Equal("Un mode de paiement nommé « espèces » existe déjà — sélectionnez-le dans la liste.", vm.ErreurMode);
        Assert.Empty(modes.Creations);
    }

    [Fact]
    public async Task AjouterModeAsync_catche_DomainException()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out var modes);
        modes.EchecCreation = new DomainException("Un mode de paiement nommé « Chèque » existe déjà.");

        vm.NouveauModeLibelle = "Chèque";
        await vm.AjouterModeCommand.ExecuteAsync(null);

        Assert.Equal("Un mode de paiement nommé « Chèque » existe déjà.", vm.ErreurMode);
    }

    /// <summary>Annule une création par erreur sans quitter la modale (2026-10-07, audit dédié) —
    /// jusqu'ici, aucun recours n'existait pour retirer un mode de paiement mal nommé. Confirmation
    /// désormais INLINE (2026-10-07, correctif) : ArchiverModeCommand n'ouvre plus de deuxième
    /// modale (ServiceModal n'en autorise qu'une à la fois — ouvrir une ConfirmationViewModel alors
    /// que cette modale est déjà la modale active levait InvalidOperationException dans
    /// l'application réelle).</summary>
    [Fact]
    public async Task ArchiverModeAsync_retire_le_mode_de_la_liste_apres_confirmation()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out var modes);
        vm.NouveauModeLibelle = "Mobile Money";
        await vm.AjouterModeCommand.ExecuteAsync(null);
        var mode = vm.ModeSelectionne!;

        vm.ArchiverModeCommand.Execute(null);
        Assert.True(vm.DemandeConfirmationArchiverMode);

        await vm.ConfirmerArchiverModeCommand.ExecuteAsync(null);

        Assert.Equal(mode.Id, modes.DernierIdArchive);
        Assert.DoesNotContain(mode, vm.ModesDisponibles);
        Assert.False(vm.DemandeConfirmationArchiverMode);
    }

    [Fact]
    public void AnnulerArchiverModeCommand_referme_la_confirmation_sans_archiver()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out var modes);
        vm.ArchiverModeCommand.Execute(null);
        Assert.True(vm.DemandeConfirmationArchiverMode);

        vm.AnnulerArchiverModeCommand.Execute(null);

        Assert.False(vm.DemandeConfirmationArchiverMode);
        Assert.Null(modes.DernierIdArchive);
    }

    [Fact]
    public void ArchiverModeCommand_est_desactive_pour_un_mode_systeme()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);

        Assert.False(vm.ArchiverModeCommand.CanExecute(null));
    }

    /// <summary>Évite un clic "Enregistrer" pendant qu'un "Ajouter" mode est encore en cours
    /// (2026-10-07, audit dédié) — même garde-fou que AssignerFraisViewModel.PeutAssigner.</summary>
    [Fact]
    public void EnregistrerCommand_est_desactive_pendant_lajout_dun_mode()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);

        vm.EstEnCoursAjoutMode = true;

        Assert.False(vm.EnregistrerCommand.CanExecute(null));
    }
}
