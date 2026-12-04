using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views.Modals;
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
    public void A_l_ouverture_la_premiere_echeance_est_cochee_avec_son_solde_et_un_numero_de_recu_au_format_attendu()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);

        Assert.Matches(FormatNumeroRecu, vm.NumeroRecu);
        Assert.Equal(2, vm.EcheanciersDisponibles.Count);
        var premiere = vm.EcheanciersDisponibles[0];
        Assert.Equal(IdEcheancier, premiere.EcheancierId);
        Assert.True(premiere.EstSelectionne);
        Assert.Equal(40000m, premiere.Montant);
        Assert.False(vm.EcheanciersDisponibles[1].EstSelectionne);
        Assert.Equal(1, vm.NombreSelectionnes);
        Assert.Equal(40000m, vm.TotalAEncaisser);
        Assert.Equal("Total à encaisser : 40 000 FCFA", vm.TexteTotal);
        Assert.Equal("Enregistrer le paiement", vm.TexteBoutonEnregistrer);
        Assert.Equal(string.Empty, vm.TexteNumerosRecus);
        Assert.False(vm.AucunEcheancier);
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
    /// <summary>Corrige un bug signalé par l'utilisateur (2026-10-01) : le solde restant n'était visible que noyé dans le libellé du menu
    /// déroulant, jamais en texte clair — incohérence avec le reçu d'un paiement (RecuView.axaml, « Solde restant sur l'année scolaire »,
    /// affiché en gras). Depuis le Point 13.1, chaque ligne de la liste montre son solde et le total est affiché sous la liste.</summary>
    [Fact]
    public void ChangerEleve_vers_un_eleve_sans_echeancier_vide_la_liste_et_le_total()
    {
        // Part explicitement d'un élève AVEC échéancier (pas null) : partir de null ne prouve rien (le setter CommunityToolkit ne
        // déclenche rien sur null -> null) ; ce départ exerce réellement le nettoyage quand on bascule vers un élève sans rien à payer.
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);
        Assert.Equal(40000m, vm.TotalAEncaisser);

        vm.EleveSelectionne = EleveSansEcheancier;

        Assert.True(vm.AucunEcheancier);
        Assert.Empty(vm.EcheanciersDisponibles);
        Assert.Equal(0, vm.NombreSelectionnes);
        Assert.Equal(0m, vm.TotalAEncaisser);
        Assert.Equal("Aucune échéance cochée.", vm.TexteTotal);
        Assert.False(vm.PeutBasculerSelection);
    }

    [Fact]
    public async Task EnregistrerAsync_refuse_un_montant_superieur_au_solde()
    {
        var paiements = new FakePaiementRepository();
        var vm = CreerViewModel(EleveAvecEcheancier, paiements, out _);
        vm.EcheanciersDisponibles[0].Montant = 999999m;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Le montant dépasse le solde de cette échéance.", vm.EcheanciersDisponibles[0].ErreurMontant);
        Assert.Null(paiements.DernierPaiement);
        Assert.Null(paiements.DernierLot);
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
        Assert.Equal(vm.NumeroRecu.Trim(), paiements.DernierPaiement.NumeroRecu);
        Assert.Null(paiements.DernierLot); // Une seule échéance cochée : l'appel d'avant, pas le lot.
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
    /// EnregistrerPaiementViewModel) n'est proposé que pour un échéancier jamais payé. Depuis le
    /// Point 13.1, le bouton est sur chaque ligne de la liste (la ligne est le paramètre de la commande).</summary>
    [Fact]
    public void ModifierEcheancierCommand_nest_executable_que_pour_un_echeancier_jamais_paye()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out _);
        var dejaPaye = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancier);
        var jamaisPaye = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye);

        Assert.False(dejaPaye.EstModifiable);
        Assert.False(vm.ModifierEcheancierCommand.CanExecute(dejaPaye));
        Assert.True(jamaisPaye.EstModifiable);
        Assert.True(vm.ModifierEcheancierCommand.CanExecute(jamaisPaye));
        Assert.False(vm.ModifierEcheancierCommand.CanExecute(null));
    }

    [Fact]
    public void ModifierEcheancier_ouvre_le_panneau_inline_prerempli()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out _);
        var jamaisPaye = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye);

        vm.ModifierEcheancierCommand.Execute(jamaisPaye);

        Assert.True(vm.DemandeModificationEcheancier);
        Assert.Same(jamaisPaye, vm.EcheancierAModifier);
        Assert.Equal(30000m, vm.MontantModification);
        Assert.False(vm.AppliquerReductionModification);
    }

    [Fact]
    public async Task ConfirmerModificationEcheancierAsync_envoie_la_modification_et_referme_le_panneau()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out var echeanciers);
        vm.ModifierEcheancierCommand.Execute(vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye));
        vm.MontantModification = 45000m;

        await vm.ConfirmerModificationEcheancierCommand.ExecuteAsync(null);

        Assert.Equal((IdEcheancierJamaisPaye, 45000m), (echeanciers.DerniereModification!.Value.Id, echeanciers.DerniereModification!.Value.Requete.MontantTotal));
        Assert.False(vm.DemandeModificationEcheancier);
        Assert.Null(vm.EcheancierAModifier);
        // L'échéance modifiée est cochée avec son nouveau solde (libellé/solde à jour), pas de retour silencieux à la première de la liste.
        var apres = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye);
        Assert.True(apres.EstSelectionne);
        Assert.Equal(45000m, apres.Solde);
        Assert.Equal(45000m, apres.Montant);
    }

    /// <summary>Modifier une échéance ne défait pas ce que l'utilisateur a déjà préparé : les autres cases et leurs montants
    /// (ici un paiement partiel de 10 000 sur la première) sont conservés.</summary>
    [Fact]
    public async Task ConfirmerModificationEcheancierAsync_garde_les_autres_cases_et_leurs_montants()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out _);
        vm.EcheanciersDisponibles[0].Montant = 10000m;
        vm.ModifierEcheancierCommand.Execute(vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye));
        vm.MontantModification = 45000m;

        await vm.ConfirmerModificationEcheancierCommand.ExecuteAsync(null);

        var premiere = vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancier);
        Assert.True(premiere.EstSelectionne);
        Assert.Equal(10000m, premiere.Montant);
        Assert.Equal(2, vm.NombreSelectionnes);
        Assert.Equal(55000m, vm.TotalAEncaisser);
    }

    [Fact]
    public async Task ConfirmerModificationEcheancierAsync_refuse_un_montant_nul_sans_appel_reseau()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out var echeanciers);
        vm.ModifierEcheancierCommand.Execute(vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye));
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
        vm.ModifierEcheancierCommand.Execute(vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye));

        await vm.ConfirmerModificationEcheancierCommand.ExecuteAsync(null);

        Assert.Equal("Cet échéancier a déjà reçu un paiement, il ne peut plus être modifié.", vm.MessageErreurModification);
        Assert.True(vm.DemandeModificationEcheancier);
    }

    [Fact]
    public void AnnulerModificationEcheancierCommand_referme_le_panneau_sans_rien_envoyer()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _, out var echeanciers);
        vm.ModifierEcheancierCommand.Execute(vm.EcheanciersDisponibles.Single(e => e.EcheancierId == IdEcheancierJamaisPaye));

        vm.AnnulerModificationEcheancierCommand.Execute(null);

        Assert.False(vm.DemandeModificationEcheancier);
        Assert.Null(vm.EcheancierAModifier);
        Assert.Null(echeanciers.DerniereModification);
    }

    // =====================================================================================================
    // Point 13.1 — payer une, plusieurs ou toutes les échéances en une fois (RAPPORT.md §123)
    // =====================================================================================================

    private static EcheancierApiDto Echeance(Guid id, Guid periode, decimal total, decimal paye, DateTime? date) =>
        new(id, IdEleveAvecEcheancier, IdTypeFrais, periode, total, date, paye, total - paye, StatutEcheancierApi.Actif);

    [Fact]
    public void Cocher_une_deuxieme_echeance_additionne_le_total_et_annonce_un_seul_recu()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);

        vm.EcheanciersDisponibles[1].EstSelectionne = true;

        Assert.Equal(30000m, vm.EcheanciersDisponibles[1].Montant); // Cocher propose le solde entier.
        Assert.Equal(2, vm.NombreSelectionnes);
        Assert.True(vm.PlusieursSelectionnes);
        Assert.Equal(70000m, vm.TotalAEncaisser);
        Assert.Equal("Total à encaisser : 70 000 FCFA (2 échéances)", vm.TexteTotal);
        Assert.Equal("Enregistrer le paiement", vm.TexteBoutonEnregistrer);
        Assert.Equal($"Un seul reçu ({vm.NumeroRecu}) pour les 2 échéances.", vm.TexteNumerosRecus);
    }

    [Fact]
    public void Un_montant_partiel_change_le_total_et_decocher_le_retire()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);
        vm.EcheanciersDisponibles[1].EstSelectionne = true;

        vm.EcheanciersDisponibles[0].Montant = 15000m;
        Assert.Equal(45000m, vm.TotalAEncaisser);

        vm.EcheanciersDisponibles[1].EstSelectionne = false;
        Assert.Equal(15000m, vm.TotalAEncaisser);
        Assert.Equal("Total à encaisser : 15 000 FCFA", vm.TexteTotal);
        Assert.Equal("Enregistrer le paiement", vm.TexteBoutonEnregistrer);
    }

    [Fact]
    public void Tout_cocher_puis_tout_decocher()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);
        Assert.True(vm.PeutBasculerSelection);
        Assert.Equal("Tout cocher", vm.TexteBasculerSelection);

        vm.BasculerSelectionCommand.Execute(null);

        Assert.All(vm.EcheanciersDisponibles, e => Assert.True(e.EstSelectionne));
        Assert.True(vm.ToutEstSelectionne);
        Assert.Equal("Tout décocher", vm.TexteBasculerSelection);
        Assert.Equal(70000m, vm.TotalAEncaisser);

        vm.BasculerSelectionCommand.Execute(null);

        Assert.All(vm.EcheanciersDisponibles, e => Assert.False(e.EstSelectionne));
        Assert.Equal("Aucune échéance cochée.", vm.TexteTotal);
        Assert.Equal("Tout cocher", vm.TexteBasculerSelection);
    }

    [Fact]
    public async Task EnregistrerAsync_refuse_quand_aucune_echeance_n_est_cochee()
    {
        var paiements = new FakePaiementRepository();
        var vm = CreerViewModel(EleveAvecEcheancier, paiements, out _);
        vm.EcheanciersDisponibles[0].EstSelectionne = false;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Cochez au moins une échéance à régler.", vm.ErreurEcheancier);
        Assert.Null(paiements.DernierPaiement);
        Assert.Null(paiements.DernierLot);

        vm.EcheanciersDisponibles[0].EstSelectionne = true; // Cocher efface l'erreur.
        Assert.Null(vm.ErreurEcheancier);
    }

    [Fact]
    public async Task EnregistrerAsync_signale_le_montant_de_chaque_ligne_fautive()
    {
        var paiements = new FakePaiementRepository();
        var vm = CreerViewModel(EleveAvecEcheancier, paiements, out _);
        vm.EcheanciersDisponibles[1].EstSelectionne = true;
        vm.EcheanciersDisponibles[0].Montant = 0m;
        vm.EcheanciersDisponibles[1].Montant = 30001m;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Le montant doit être strictement positif.", vm.EcheanciersDisponibles[0].ErreurMontant);
        Assert.Equal("Le montant dépasse le solde de cette échéance.", vm.EcheanciersDisponibles[1].ErreurMontant);
        Assert.Null(paiements.DernierPaiement);
        Assert.Null(paiements.DernierLot);
    }

    [Fact]
    public async Task Une_erreur_de_montant_disparait_des_que_le_montant_change()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);
        vm.EcheanciersDisponibles[0].Montant = 999999m;
        await vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.NotNull(vm.EcheanciersDisponibles[0].ErreurMontant);

        vm.EcheanciersDisponibles[0].Montant = 5000m;

        Assert.Null(vm.EcheanciersDisponibles[0].ErreurMontant);
    }

    [Fact]
    public async Task Plusieurs_echeances_cochees_sont_envoyees_en_un_lot_sous_un_seul_numero_de_recu()
    {
        var paiements = new FakePaiementRepository();
        var vm = CreerViewModel(EleveAvecEcheancier, paiements, out _);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);
        vm.EcheanciersDisponibles[1].EstSelectionne = true;
        vm.EcheanciersDisponibles[1].Montant = 12000m;
        vm.NumeroRecu = "REC-MANUEL-7";
        vm.Motif = "Frais de l'année";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Null(paiements.DernierPaiement);
        var lot = paiements.DernierLot!;
        Assert.Equal(IdEleveAvecEcheancier, lot.EleveId);
        Assert.Equal(ModeEspeces.Id, lot.ModePaiementId);
        Assert.Equal(2, lot.Lignes.Count);
        Assert.Equal((IdEcheancier, 40000m, "REC-MANUEL-7", "Frais de l'année"), (lot.Lignes[0].EcheancierId, lot.Lignes[0].Montant, lot.Lignes[0].NumeroRecu, lot.Lignes[0].MotifRecu));
        Assert.Equal((IdEcheancierJamaisPaye, 12000m, "REC-MANUEL-7", "Frais de l'année"), (lot.Lignes[1].EcheancierId, lot.Lignes[1].Montant, lot.Lignes[1].NumeroRecu, lot.Lignes[1].MotifRecu));
        Assert.True(resultat); // La modale se ferme en annonçant l'enregistrement.
    }

    [Fact]
    public async Task Une_seule_echeance_cochee_garde_le_numero_de_recu_tel_quel()
    {
        var paiements = new FakePaiementRepository();
        var vm = CreerViewModel(EleveAvecEcheancier, paiements, out _);
        vm.NumeroRecu = "  REC-PAPIER-0042  ";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("REC-PAPIER-0042", paiements.DernierPaiement!.NumeroRecu);
    }

    [Fact]
    public async Task Un_numero_de_50_caracteres_passe_aussi_pour_plusieurs_echeances()
    {
        var paiements = new FakePaiementRepository();
        var vm = CreerViewModel(EleveAvecEcheancier, paiements, out _);
        vm.NumeroRecu = new string('A', 50);
        vm.EcheanciersDisponibles[0].EstSelectionne = true;
        vm.EcheanciersDisponibles[1].EstSelectionne = true; // Travail 16 : plus de suffixe, un seul reçu.

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Null(vm.ErreurNumeroRecu);
        Assert.NotNull(paiements.DernierLot);
        Assert.StartsWith("Paiement de ", vm.MessageSucces);
        Assert.EndsWith($"FCFA enregistré : reçu {new string('A', 50)} prêt à imprimer.", vm.MessageSucces);
    }

    /// <summary>Travail 16 : « Répartir » remplit de la plus ancienne à la plus récente, sans dépasser le reste dû ; l'excédent est signalé.</summary>
    [Fact]
    public void Repartir_remplit_dans_l_ordre_sans_depasser_le_reste()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);
        var premier = vm.EcheanciersDisponibles[0].Solde;

        vm.MontantRecu = premier + 1000m;
        vm.RepartirMontantCommand.Execute(null);

        Assert.Equal(premier, vm.EcheanciersDisponibles[0].Montant);
        Assert.Equal(1000m, vm.EcheanciersDisponibles[1].Montant);
        Assert.Equal(premier + 1000m, vm.TotalAEncaisser);
        Assert.False(vm.RepartitionEnErreur);

        vm.MontantRecu = vm.EcheanciersDisponibles.Sum(e => e.Solde) + 500m;
        vm.RepartirMontantCommand.Execute(null);
        Assert.True(vm.RepartitionEnErreur);
        Assert.Contains("500 FCFA n'ont pas été placés", vm.MessageRepartition);
        Assert.All(vm.EcheanciersDisponibles, l => Assert.Equal(l.Solde, l.Montant));
    }

    [Fact]
    public void Repartir_sans_montant_ou_avec_des_centimes_le_dit()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);
        vm.RepartirMontantCommand.Execute(null);
        Assert.Equal("Saisissez le montant remis par le parent.", vm.MessageRepartition);
        vm.MontantRecu = 100.5m;
        vm.RepartirMontantCommand.Execute(null);
        Assert.Equal("Le montant se saisit en francs entiers.", vm.MessageRepartition);
    }

    [Fact]
    public async Task Un_lot_refuse_reste_a_l_ecran_avec_le_message_et_les_cases_cochees()
    {
        var paiements = new FakePaiementRepository { EchecLot = new DomainException("Le numéro de reçu « REC-1-2 » est déjà utilisé. Générez-en un nouveau.") };
        var vm = CreerViewModel(EleveAvecEcheancier, paiements, out _);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);
        vm.BasculerSelectionCommand.Execute(null);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Le numéro de reçu « REC-1-2 » est déjà utilisé. Générez-en un nouveau.", vm.MessageErreur);
        Assert.Null(resultat);
        Assert.Equal(2, vm.NombreSelectionnes);
        Assert.False(vm.EstEnCours);
    }

    [Fact]
    public void Les_echeances_sont_classees_de_la_plus_ancienne_a_la_plus_recente_et_la_plus_ancienne_est_cochee()
    {
        var tard = Guid.NewGuid();
        var tot = Guid.NewGuid();
        var sansDate = Guid.NewGuid();
        var periodes = new Dictionary<Guid, string> { [tard] = "Trimestre 3", [tot] = "Trimestre 1", [sansDate] = "Trimestre 2" };
        var echeanciers = new[]
        {
            Echeance(Guid.NewGuid(), tard, 10000m, 0m, new DateTime(2027, 4, 15)),
            Echeance(Guid.NewGuid(), sansDate, 10000m, 0m, null),
            Echeance(Guid.NewGuid(), tot, 10000m, 0m, new DateTime(2026, 10, 15)),
        };

        var vm = new EnregistrerPaiementViewModel(
            EleveAvecEcheancier, [EleveAvecEcheancier], echeanciers, new Dictionary<Guid, string> { [IdTypeFrais] = "Scolarité" }, periodes,
            [ModeEspeces], new FakeModePaiementRepository(), new FakePaiementRepository(), new FakeEcheancierRepository(echeanciers));

        Assert.Equal(
            ["Scolarité — Trimestre 1", "Scolarité — Trimestre 3", "Scolarité — Trimestre 2"],
            vm.EcheanciersDisponibles.Select(e => e.Libelle));
        Assert.Equal([true, false, false], vm.EcheanciersDisponibles.Select(e => e.EstSelectionne));
    }

    [Fact]
    public void Une_echeance_depassee_est_en_retard_une_echeance_a_venir_ne_l_est_pas()
    {
        var passee = Echeance(Guid.NewGuid(), IdPeriodeFrais, 10000m, 0m, DateTime.Today.AddDays(-3));
        var future = Echeance(Guid.NewGuid(), IdPeriodeFrais2, 10000m, 0m, DateTime.Today.AddDays(30));
        var sansDate = Echeance(Guid.NewGuid(), IdPeriodeFrais, 10000m, 0m, null);
        var ignore = () => { };

        var lignePassee = new EcheancierPaiementLigne(passee, "A", ignore);
        var ligneFuture = new EcheancierPaiementLigne(future, "B", ignore);
        var ligneSansDate = new EcheancierPaiementLigne(sansDate, "C", ignore);

        Assert.True(lignePassee.EstEnRetard);
        Assert.False(ligneFuture.EstEnRetard);
        Assert.False(ligneSansDate.EstEnRetard);
        Assert.Equal("Sans date d'échéance", ligneSansDate.EcheanceTexte);
        Assert.Equal($"Échéance {future.Echeance!.Value.ToString("d MMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))}", ligneFuture.EcheanceTexte);
        Assert.Equal("Reste 10 000 FCFA", ligneFuture.SoldeTexte);
    }

    // =====================================================================================================
    // Rendu
    // =====================================================================================================

    [AvaloniaFact]
    public void La_liste_se_dessine_avec_une_case_par_echeance_et_un_total_qui_suit_les_cases()
    {
        var vm = CreerViewModel(EleveAvecEcheancier, new FakePaiementRepository(), out _);
        var vue = new EnregistrerPaiementView { DataContext = vm };
        var fenetre = new Window { Width = 900, Height = 900, Content = vue };
        fenetre.Show();

        // Le panneau « Modifier » (masqué) porte sa propre case « Accorder une réduction » : seules les cases visibles comptent.
        var cases = vue.GetVisualDescendants().OfType<CheckBox>().Where(c => c.IsEffectivelyVisible).ToList();
        Assert.Equal(2, cases.Count);
        Assert.Contains(vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text), t => t == "Total à encaisser : 40 000 FCFA");
        Assert.Contains(vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text), t => t == "Scolarité — Trimestre 2");

        cases[1].IsChecked = true;

        Assert.True(vm.EcheanciersDisponibles[1].EstSelectionne);
        Assert.Contains(vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text), t => t == "Total à encaisser : 70 000 FCFA (2 échéances)");
    }
}
