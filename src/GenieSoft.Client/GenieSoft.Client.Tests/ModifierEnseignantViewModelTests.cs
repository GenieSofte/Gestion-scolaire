using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la rigueur ajoutée à ModifierEnseignantViewModel le 2026-10-04
/// (RAPPORT.md §42, même rigueur que ModifierEleveViewModel — §39.16) :
/// validation vivante, bornes alignées sur ModifierEnseignantValidator, Sexe
/// en ComboBox (plus de TextBox libre), Email et Matières enseignées
/// désormais éditables, Code enseignant affiché en lecture seule, message
/// d'échec personnalisé, statut vide signalé explicitement. Aucun test
/// n'existait pour ce ViewModel avant cette revue.
/// </summary>
public class ModifierEnseignantViewModelTests
{
    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public List<(Guid EnseignantId, ModifierEnseignantApiRequest Requete)> Modifications { get; } = [];
        public Exception? EchecModification { get; set; }

        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();

        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
        {
            if (EchecModification is not null) throw EchecModification;
            Modifications.Add((enseignantId, requete));
            return Task.CompletedTask;
        }
    }

    private static readonly Guid IdMatiereMaths = Guid.NewGuid();
    private static readonly Guid IdMatierePhysique = Guid.NewGuid();

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>(
                [new MatiereApiDto(IdMatiereMaths, "Mathématiques", null), new MatiereApiDto(IdMatierePhysique, "Physique", null)]);

        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static readonly Guid IdStatut = Guid.NewGuid();
    private static readonly StatutEnseignantApiDto StatutPermanent = new(IdStatut, "PERMANENT", "Permanent", true);

    private static EnseignantLigne CreerEnseignantLigne(string? sexe = "Féminin", IReadOnlyList<Guid>? matiereIds = null) =>
        new(Guid.NewGuid(), "Fatima", "Souley", IdStatut, actif: true,
            codeEnseignant: "ENS-001", sexe: sexe, telephone: "90000000",
            qualification: "Licence", specialite: "Français", email: "fatima@ecole.ne",
            matiereIds: matiereIds ?? [IdMatiereMaths]);

    private static async Task<ModifierEnseignantViewModel> CreerEtAttendreChargementAsync(
        EnseignantLigne? enseignant = null, FakeEnseignantRepository? enseignants = null, IReadOnlyList<StatutEnseignantApiDto>? statuts = null)
    {
        var vm = new ModifierEnseignantViewModel(
            enseignant ?? CreerEnseignantLigne(), statuts ?? [StatutPermanent], enseignants ?? new FakeEnseignantRepository(), new FakeMatiereRepository());
        for (var i = 0; i < 50 && vm.EstChargementMatieres; i++) await Task.Delay(10);
        return vm;
    }

    [Fact]
    public async Task Constructeur_prerempli_tous_les_champs_et_precoche_les_matieres_enseignees()
    {
        var vm = await CreerEtAttendreChargementAsync();

        Assert.Equal("Fatima", vm.Prenom);
        Assert.Equal("Souley", vm.Nom);
        Assert.Equal("ENS-001", vm.CodeEnseignantAffiche);
        Assert.Equal(0, vm.SexeIndex);
        Assert.Equal("90000000", vm.Telephone);
        Assert.Equal("fatima@ecole.ne", vm.Email);
        Assert.Equal(2, vm.MatieresDisponibles.Count);
        Assert.True(vm.MatieresDisponibles[0].EstCoche);
        Assert.False(vm.MatieresDisponibles[1].EstCoche);
    }

    [Fact]
    public async Task Constructeur_retombe_sur_aucun_sexe_si_la_valeur_historique_ne_correspond_a_rien()
    {
        var vm = await CreerEtAttendreChargementAsync(CreerEnseignantLigne(sexe: "Autre chose"));

        Assert.Equal(-1, vm.SexeIndex);
    }

    [Fact]
    public void Code_enseignant_absent_affiche_un_tiret()
    {
        var enseignant = new EnseignantLigne(Guid.NewGuid(), "Fatima", "Souley", IdStatut, true);
        var vm = new ModifierEnseignantViewModel(enseignant, [StatutPermanent], new FakeEnseignantRepository(), new FakeMatiereRepository());

        Assert.Equal("—", vm.CodeEnseignantAffiche);
    }

    [Fact]
    public async Task Prenom_trop_long_est_signale_en_direct_puis_se_dissipe_une_fois_corrige()
    {
        var vm = await CreerEtAttendreChargementAsync();

        vm.Prenom = new string('A', 101);
        Assert.NotNull(vm.PrenomErreur);

        vm.Prenom = "Fatima";
        Assert.Null(vm.PrenomErreur);
    }

    [Fact]
    public async Task Telephone_refuse_au_dela_de_30_caracteres()
    {
        var vm = await CreerEtAttendreChargementAsync();

        vm.Telephone = new string('1', 31);

        Assert.Equal("Le téléphone ne doit pas dépasser 30 caractères.", vm.TelephoneErreur);
    }

    [Fact]
    public async Task Email_invalide_est_signale_en_direct()
    {
        var vm = await CreerEtAttendreChargementAsync();

        vm.Email = "pas-un-email";
        Assert.Equal("Cette adresse email n'est pas valide.", vm.EmailErreur);

        vm.Email = "amadou@ecole.ne";
        Assert.Null(vm.EmailErreur);
    }

    [Fact]
    public async Task Aucun_statut_configure_est_signale_explicitement_plutot_quun_obligatoire_sans_issue()
    {
        var vm = await CreerEtAttendreChargementAsync(statuts: []);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Aucun statut d'enseignant configuré — rendez-vous dans Paramètres > Académique pour en créer un.", vm.StatutErreur);
    }

    /// <summary>RAPPORT.md §42 : Email et Matières enseignées sont désormais
    /// réellement envoyés — jusqu'alors saisis à la création mais jamais
    /// corrigeables depuis cette modale.</summary>
    [Fact]
    public async Task EnregistrerAsync_envoie_lemail_et_remplace_integralement_les_matieres_cochees()
    {
        var enseignant = CreerEnseignantLigne(matiereIds: [IdMatiereMaths]);
        var enseignants = new FakeEnseignantRepository();
        var vm = await CreerEtAttendreChargementAsync(enseignant, enseignants);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        vm.Email = "fatima.souley@ecole.ne";
        vm.MatieresDisponibles[0].EstCoche = false;
        vm.MatieresDisponibles[1].EstCoche = true;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Single(enseignants.Modifications);
        var (enseignantId, requete) = enseignants.Modifications[0];
        Assert.Equal(enseignant.Id, enseignantId);
        Assert.Equal("fatima.souley@ecole.ne", requete.Email);
        Assert.Equal([IdMatierePhysique], requete.MatiereIds);
        Assert.True(resultat);
    }

    [Fact]
    public async Task Echec_de_lenregistrement_nomme_lenseignant_dans_le_message()
    {
        var enseignants = new FakeEnseignantRepository { EchecModification = new AppelApiEchoueException("Erreur serveur.") };
        var vm = await CreerEtAttendreChargementAsync(enseignants: enseignants);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Impossible de modifier Fatima Souley : Erreur serveur.", vm.MessageErreur);
    }

    [Fact]
    public async Task Annuler_ferme_la_modale_sans_appeler_lApi()
    {
        var enseignants = new FakeEnseignantRepository();
        var vm = await CreerEtAttendreChargementAsync(enseignants: enseignants);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        vm.AnnulerCommand.Execute(null);

        Assert.False(resultat);
        Assert.Empty(enseignants.Modifications);
    }
}
