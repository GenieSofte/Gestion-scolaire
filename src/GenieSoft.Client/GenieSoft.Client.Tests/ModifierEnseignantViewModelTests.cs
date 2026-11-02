using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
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
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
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

    // ----- RAPPORT.md §108 : erreurs locales et matières protégées -----

    [Fact]
    public async Task Une_erreur_du_domaine_est_reprise_telle_quelle_car_ecrite_pour_l_utilisateur()
    {
        var enseignants = new FakeEnseignantRepository { EchecModification = new DomainException("Enseignant introuvable.") };
        var vm = await CreerEtAttendreChargementAsync(enseignants: enseignants);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Impossible de modifier Fatima Souley : Enseignant introuvable.", vm.MessageErreur);
        Assert.False(vm.EstEnCours);
    }

    /// <summary>Avant, seules les erreurs d'API et de réseau étaient attrapées : une erreur de la base locale (SQLite) remontait à l'application au lieu d'un message.</summary>
    [Fact]
    public async Task Une_erreur_technique_locale_donne_un_message_sans_detail_technique_et_ne_plante_pas()
    {
        var enseignants = new FakeEnseignantRepository { EchecModification = new InvalidOperationException("SQLite Error 5: 'database is locked'") };
        var vm = await CreerEtAttendreChargementAsync(enseignants: enseignants);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("La modification de Fatima Souley n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.", vm.MessageErreur);
        Assert.DoesNotContain("SQLite", vm.MessageErreur);
        Assert.Null(resultat);
        Assert.False(vm.EstEnCours);
    }

    private sealed class MatiereRepositoryEnPanne : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => throw new InvalidOperationException("Panne simulée de la base locale");
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Défaut découvert à l'audit du §107 : si la liste des matières n'avait pas pu être lue (ou pas encore), l'enregistrement envoyait une liste VIDE et effaçait TOUTES les matières
    /// de l'enseignant. Désormais, sans liste lue, aucune liste n'est envoyée (null = ne pas toucher) et l'utilisateur est prévenu.</summary>
    [Fact]
    public async Task Si_la_liste_des_matieres_est_illisible_l_enregistrement_ne_touche_pas_aux_matieres_et_previent()
    {
        var enseignants = new FakeEnseignantRepository();
        var vm = new ModifierEnseignantViewModel(CreerEnseignantLigne(), [StatutPermanent], enseignants, new MatiereRepositoryEnPanne());
        for (var i = 0; i < 50 && vm.EstChargementMatieres; i++) await Task.Delay(10);

        Assert.True(vm.AUnMessageMatieres);
        Assert.Equal("La liste des matières n'a pas pu être chargée : les matières enseignées actuelles de cet enseignant resteront inchangées.", vm.MessageMatieres);
        Assert.DoesNotContain("Panne simulée", vm.MessageMatieres);

        vm.Telephone = "91111111";
        await vm.EnregistrerCommand.ExecuteAsync(null);

        var (_, requete) = Assert.Single(enseignants.Modifications);
        Assert.Null(requete.MatiereIds);
        Assert.Equal("91111111", requete.Telephone);
    }

    [Fact]
    public async Task Une_liste_de_matieres_lue_et_decochee_retire_bien_toutes_les_matieres_volontairement()
    {
        var enseignants = new FakeEnseignantRepository();
        var vm = await CreerEtAttendreChargementAsync(enseignants: enseignants);
        foreach (var matiere in vm.MatieresDisponibles) matiere.EstCoche = false;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal([], Assert.Single(enseignants.Modifications).Requete.MatiereIds);
        Assert.False(vm.AUnMessageMatieres);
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

    [Fact]
    public async Task Le_numero_de_carte_d_identite_et_les_annees_d_experience_sont_preremplis_et_renvoyes()
    {
        var enseignants = new FakeEnseignantRepository();
        var ligne = new EnseignantLigne(Guid.NewGuid(), "Fatima", "Souley", IdStatut, actif: true,
            numeroCarteIdentite: "NE-1234567", anneesExperience: 11);
        var vm = await CreerEtAttendreChargementAsync(ligne, enseignants);

        Assert.Equal("NE-1234567", vm.NumeroCarteIdentite);
        Assert.Equal(11, vm.AnneesExperience);

        vm.AnneesExperience = 12;
        await vm.EnregistrerCommand.ExecuteAsync(null);

        var (_, requete) = Assert.Single(enseignants.Modifications);
        Assert.Equal("NE-1234567", requete.NumeroCarteIdentite);
        Assert.Equal(12, requete.AnneesExperience);
    }

    [Fact]
    public async Task Vider_le_numero_de_carte_d_identite_l_efface()
    {
        var enseignants = new FakeEnseignantRepository();
        var ligne = new EnseignantLigne(Guid.NewGuid(), "Fatima", "Souley", IdStatut, actif: true, numeroCarteIdentite: "NE-1234567");
        var vm = await CreerEtAttendreChargementAsync(ligne, enseignants);

        vm.NumeroCarteIdentite = "   ";
        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Null(Assert.Single(enseignants.Modifications).Requete.NumeroCarteIdentite);
    }

    [Fact]
    public async Task Un_numero_de_carte_d_identite_trop_long_est_signale_et_rien_n_est_envoye()
    {
        var enseignants = new FakeEnseignantRepository();
        var vm = await CreerEtAttendreChargementAsync(enseignants: enseignants);

        vm.NumeroCarteIdentite = new string('1', 51);
        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Le numéro de carte d'identité ne doit pas dépasser 50 caractères.", vm.NumeroCarteIdentiteErreur);
        Assert.Empty(enseignants.Modifications);
    }
}
