using System;
using System.Collections.Generic;
using System.Linq;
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
    private static readonly Guid IdEcheancierJamaisPaye = Guid.NewGuid();
    private static readonly Guid IdPeriodeFrais2 = Guid.NewGuid();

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
        public CreerPaiementsApiRequest? DernierLot { get; private set; }
        public Exception? EchecLot { get; set; }
        public Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PaiementApiDto>>([]);
        public Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct)
        {
            DernierPaiement = requete;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task<IReadOnlyList<Guid>> CreerPaiementsAsync(CreerPaiementsApiRequest requete, CancellationToken ct)
        {
            if (EchecLot is { } ex) return Task.FromException<IReadOnlyList<Guid>>(ex);
            DernierLot = requete;
            return Task.FromResult<IReadOnlyList<Guid>>(requete.Lignes.Select(_ => Guid.NewGuid()).ToList());
        }
    }

    /// <summary>Mutable (2026-10-12, ajout de "Modifier") : ModifierEcheancierAsync applique
    /// réellement la requête sur l'entrée correspondante, pour qu'ObtenirEcheanciersAsync (rappelé
    /// par le ViewModel juste après) renvoie des données à jour — même esprit qu'un vrai aller-retour
    /// serveur, sans dépendre d'un ordre d'appel particulier.</summary>
    private sealed class FakeEcheancierRepository : IEcheancierRepository
    {
        private readonly List<EcheancierApiDto> _echeanciers;
        public (Guid Id, ModifierEcheancierApiRequest Requete)? DerniereModification { get; private set; }
        public Exception? EchecModification { get; set; }

        public FakeEcheancierRepository(IEnumerable<EcheancierApiDto> echeanciers) => _echeanciers = [.. echeanciers];

        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EcheancierApiDto>>([.. _echeanciers]);

        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task<IReadOnlyList<AssignationEleveApiDto>> ObtenirAssignationsParEleveAsync(CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct)
        {
            DerniereModification = (id, requete);
            if (EchecModification is { } ex) return Task.FromException(ex);

            var index = _echeanciers.FindIndex(e => e.Id == id);
            var existant = _echeanciers[index];
            _echeanciers[index] = existant with
            {
                MontantTotal = requete.MontantTotal, Echeance = requete.Echeance,
                MontantReduction = requete.MontantReduction, MotifReduction = requete.MotifReduction,
                Solde = requete.MontantTotal - requete.MontantReduction - existant.MontantPaye,
            };
            return Task.CompletedTask;
        }
    }

    private static EnregistrerPaiementViewModel CreerViewModel(EleveApiDto? eleveInitial, FakePaiementRepository paiements, out FakeModePaiementRepository modes)
        => CreerViewModel(eleveInitial, paiements, out modes, out _);

    private static EnregistrerPaiementViewModel CreerViewModel(
        EleveApiDto? eleveInitial, FakePaiementRepository paiements, out FakeModePaiementRepository modes, out FakeEcheancierRepository echeanciers)
    {
        modes = new FakeModePaiementRepository();
        var echeancier = new EcheancierApiDto(IdEcheancier, IdEleveAvecEcheancier, IdTypeFrais, IdPeriodeFrais, 60000m, null, 20000m, 40000m, StatutEcheancierApi.Actif);
        // Jamais payé (MontantPaye = 0) — seul celui-ci doit se prêter à "Modifier" (distinct de
        // Solde > 0, qui n'exclurait que le cas entièrement réglé) ; en 2e position pour ne pas
        // changer la sélection par défaut (FirstOrDefault) des tests déjà écrits ci-dessus.
        var echeancierJamaisPaye = new EcheancierApiDto(IdEcheancierJamaisPaye, IdEleveAvecEcheancier, IdTypeFrais, IdPeriodeFrais2, 30000m, null, 0m, 30000m, StatutEcheancierApi.Actif);
        echeanciers = new FakeEcheancierRepository([echeancier, echeancierJamaisPaye]);
        var nomsType = new Dictionary<Guid, string> { [IdTypeFrais] = "Scolarité" };
        var libellesPeriode = new Dictionary<Guid, string> { [IdPeriodeFrais] = "Trimestre 1", [IdPeriodeFrais2] = "Trimestre 2" };

        return new EnregistrerPaiementViewModel(
            eleveInitial, [EleveAvecEcheancier, EleveSansEcheancier], [echeancier, echeancierJamaisPaye], nomsType, libellesPeriode,
            [ModeEspeces], modes, paiements, echeanciers);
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

    /// <summary>Bug réel signalé le 2026-10-12 : la seule façon de corriger un échéancier mal
    /// saisi était d'en assigner un second, dépassant silencieusement le tarif de la grille pour
    /// cette période — "Modifier" (INLINE, pas une deuxième modale, voir la remarque de tête de
    /// EnregistrerPaiementViewModel) n'est proposé que pour un échéancier jamais payé.</summary>
    [Fact]
    public void ModifierEcheancierCommand_nest_executable_que_pour_un_echeancier_jamais_paye()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out _);

        vm.EcheancierSelectionne = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancier);
        Assert.False(vm.EcheancierSelectionne.EstModifiable);
        Assert.False(vm.ModifierEcheancierCommand.CanExecute(null));

        vm.EcheancierSelectionne = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye);
        Assert.True(vm.EcheancierSelectionne.EstModifiable);
        Assert.True(vm.ModifierEcheancierCommand.CanExecute(null));
    }

    [Fact]
    public void ModifierEcheancier_ouvre_le_panneau_inline_prerempli()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out _);
        vm.EcheancierSelectionne = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye);

        vm.ModifierEcheancierCommand.Execute(null);

        Assert.True(vm.DemandeModificationEcheancier);
        Assert.Equal(30000m, vm.MontantModification);
        Assert.False(vm.AppliquerReductionModification);
    }

    [Fact]
    public async Task ConfirmerModificationEcheancierAsync_envoie_la_modification_et_referme_le_panneau()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out var echeanciers);
        vm.EcheancierSelectionne = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye);
        vm.ModifierEcheancierCommand.Execute(null);
        vm.MontantModification = 45000m;

        await vm.ConfirmerModificationEcheancierCommand.ExecuteAsync(null);

        Assert.Equal((IdEcheancierJamaisPaye, 45000m), (echeanciers.DerniereModification!.Value.Id, echeanciers.DerniereModification!.Value.Requete.MontantTotal));
        Assert.False(vm.DemandeModificationEcheancier);
        // Sélection conservée sur le MÊME échéancier (libellé/solde à jour), pas de retour
        // silencieux au premier de la liste (voir RafraichirEcheanciers(conserverId)).
        Assert.Equal(IdEcheancierJamaisPaye, vm.EcheancierSelectionne!.EcheancierId);
        Assert.Equal(45000m, vm.EcheancierSelectionne.Solde);
    }

    [Fact]
    public async Task ConfirmerModificationEcheancierAsync_refuse_un_montant_nul_sans_appel_reseau()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out var echeanciers);
        vm.EcheancierSelectionne = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye);
        vm.ModifierEcheancierCommand.Execute(null);
        vm.MontantModification = 0m;

        await vm.ConfirmerModificationEcheancierCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErreurMontantModification);
        Assert.Null(echeanciers.DerniereModification);
        Assert.True(vm.DemandeModificationEcheancier);
    }

    [Fact]
    public async Task ConfirmerModificationEcheancierAsync_catche_DomainException()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out var echeanciers);
        echeanciers.EchecModification = new DomainException("Cet échéancier a déjà reçu un paiement, il ne peut plus être modifié.");
        vm.EcheancierSelectionne = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye);
        vm.ModifierEcheancierCommand.Execute(null);

        await vm.ConfirmerModificationEcheancierCommand.ExecuteAsync(null);

        Assert.Equal("Cet échéancier a déjà reçu un paiement, il ne peut plus être modifié.", vm.MessageErreurModification);
        Assert.True(vm.DemandeModificationEcheancier);
    }

    [Fact]
    public void AnnulerModificationEcheancierCommand_referme_le_panneau_sans_rien_envoyer()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out var echeanciers);
        vm.EcheancierSelectionne = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye);
        vm.ModifierEcheancierCommand.Execute(null);

        vm.AnnulerModificationEcheancierCommand.Execute(null);

        Assert.False(vm.DemandeModificationEcheancier);
        Assert.Null(echeanciers.DerniereModification);
    }
}
