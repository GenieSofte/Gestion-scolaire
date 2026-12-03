using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre la carte « Décisions définitives » (RAPPORT.md §93) : état réel lu en base, droits, échec de
/// chargement, ouverture de l'assistant et message de la carte après sa fermeture.</summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresStructureViewModelTests : IDisposable
{
    public ParametresStructureViewModelTests() => SessionUtilisateur.Fermer();

    /// <summary>La session est un état statique partagé : on la referme après chaque test pour ne rien laisser aux suivants.</summary>
    public void Dispose() => SessionUtilisateur.Fermer();

    private sealed record Contexte(
        ParametresStructureViewModel Vm, FauxEtablissement Etab, FauxTypesEnseignement Types, FauxCycles Cycles,
        FauxReverification Reverif, FauxServiceModal Modal);

    private static async Task<Contexte> CreerAsync(Action<FauxEtablissement, FauxTypesEnseignement, FauxCycles>? preparer = null)
    {
        var etab = new FauxEtablissement();
        var types = new FauxTypesEnseignement();
        var cycles = new FauxCycles();
        preparer?.Invoke(etab, types, cycles);
        var reverif = new FauxReverification();
        var modal = new FauxServiceModal();
        var vm = new ParametresStructureViewModel(etab, types, cycles, reverif, modal);
        for (var i = 0; i < 300 && vm.EstEnChargement; i++) await Task.Delay(10);
        return new Contexte(vm, etab, types, cycles, reverif, modal);
    }

    private static void ConnecterAdministrateur() => SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Admin Test",
        [CodesPermission.EtablissementModifier, CodesPermission.EtablissementCycleCreer, CodesPermission.EtablissementTypeEnseignementCreer]);

    // ---------- État lu en base ----------

    [Fact]
    public async Task L_etat_affiche_vient_de_la_base_avec_la_date_d_activation_des_decisions_prises()
    {
        var c = await CreerAsync((etab, types, cycles) =>
        {
            etab.Etablissement = etab.Etablissement with { NumeroAgrement = "MEP/A-2019-00214" };
            cycles.Preactiver(CycleApi.Primaire, new DateTime(2026, 10, 12, 12, 0, 0, DateTimeKind.Utc));
            types.Preactiver(TypeEnseignementApi.General, new DateTime(2026, 10, 13, 12, 0, 0, DateTimeKind.Utc));
        });

        Assert.True(c.Vm.Agrement.EstDefinie);
        Assert.Equal("MEP/A-2019-00214 — défini, ne peut plus être modifié", c.Vm.Agrement.EtatTexte);

        var primaire = c.Vm.Cycles.Single(x => x.Cycle == CycleApi.Primaire);
        Assert.True(primaire.EstDefinie);
        Assert.StartsWith("Activé le ", primaire.EtatTexte);
        Assert.Contains("/10/2026", primaire.EtatTexte);

        var college = c.Vm.Cycles.Single(x => x.Cycle == CycleApi.College);
        Assert.False(college.EstDefinie);
        Assert.Equal("Non activé", college.EtatTexte);

        Assert.True(c.Vm.Types.Single(x => x.TypeEnseignement == TypeEnseignementApi.General).EstDefinie);
        Assert.False(c.Vm.Types.Single(x => x.TypeEnseignement == TypeEnseignementApi.Professionnel).EstDefinie);
        Assert.False(c.Vm.TypeProfessionnelActif);
        Assert.True(c.Vm.AEncoreADefinir);
    }

    [Fact]
    public async Task Sans_numero_d_agrement_la_ligne_dit_non_defini()
    {
        var c = await CreerAsync();

        Assert.False(c.Vm.Agrement.EstDefinie);
        Assert.Equal("Non défini", c.Vm.Agrement.EtatTexte);
    }

    [Fact]
    public async Task Le_type_professionnel_actif_est_expose_pour_l_onglet_Academique()
    {
        var c = await CreerAsync((_, types, _) => types.Preactiver(TypeEnseignementApi.Professionnel));

        Assert.True(c.Vm.TypeProfessionnelActif);
    }

    [Fact]
    public async Task Les_6_decisions_de_structure_et_le_numero_d_agrement_sont_proposes_dans_l_ordre_d_affichage()
    {
        var c = await CreerAsync();

        Assert.Equal(new[] { "Jardin d'enfants", "Primaire", "Collège", "Lycée" }, c.Vm.Cycles.Select(x => x.Libelle));
        Assert.Equal(new[] { "Général", "Professionnel" }, c.Vm.Types.Select(x => x.Libelle));
        Assert.Equal("Numéro d'agrément", c.Vm.Agrement.Libelle);
    }

    [Fact]
    public async Task Une_premiere_configuration_sans_aucun_cycle_ni_type_est_signalee()
    {
        var c = await CreerAsync();

        Assert.True(c.Vm.AucuneStructureDefinie);
        Assert.True(c.Vm.PeutDefinir);
    }

    [Fact]
    public async Task Une_fois_un_cycle_active_ce_n_est_plus_une_premiere_configuration()
    {
        var c = await CreerAsync((_, _, cycles) => cycles.Preactiver(CycleApi.Lycee));

        Assert.False(c.Vm.AucuneStructureDefinie);
    }

    [Fact]
    public async Task Quand_tout_est_decide_il_n_y_a_plus_rien_a_definir_et_l_assistant_ne_s_ouvre_pas()
    {
        var c = await CreerAsync((etab, types, cycles) =>
        {
            etab.Etablissement = etab.Etablissement with { NumeroAgrement = "AG-1" };
            foreach (var cycle in new[] { CycleApi.Prescolaire, CycleApi.Primaire, CycleApi.College, CycleApi.Lycee }) cycles.Preactiver(cycle);
            types.Preactiver(TypeEnseignementApi.General);
            types.Preactiver(TypeEnseignementApi.Professionnel);
        });

        Assert.False(c.Vm.AEncoreADefinir);
        Assert.False(c.Vm.PeutDefinir);

        await c.Vm.OuvrirAssistantCommand.ExecuteAsync(null);
        Assert.Equal(0, c.Modal.NombreOuvertures);
    }

    // ---------- Échec de chargement ----------

    [Fact]
    public async Task Un_echec_de_chargement_n_affiche_aucun_etat_suppose_et_interdit_d_agir()
    {
        var c = await CreerAsync((etab, _, _) => etab.EchecLecture = new DomainException("Établissement introuvable en local — synchronisez d'abord."));

        Assert.True(c.Vm.ChargementEchoue);
        Assert.Equal("Établissement introuvable en local — synchronisez d'abord.", c.Vm.ErreurChargement);
        Assert.False(c.Vm.PeutDefinir);
        Assert.False(c.Vm.AAfficherAide);
        Assert.False(c.Vm.AucuneStructureDefinie);
    }

    [Fact]
    public async Task Un_echec_de_chargement_inattendu_n_expose_aucun_detail_technique()
    {
        var c = await CreerAsync((_, types, _) => types.EchecLecture = new InvalidOperationException("SQLite Error 1: 'no such table'"));

        Assert.True(c.Vm.ChargementEchoue);
        Assert.DoesNotContain("SQLite", c.Vm.ErreurChargement);
    }

    [Fact]
    public async Task Reessayer_apres_un_echec_recharge_l_etat()
    {
        var c = await CreerAsync((_, _, cycles) => cycles.EchecLecture = new DomainException("Indisponible."));
        Assert.True(c.Vm.ChargementEchoue);

        c.Cycles.EchecLecture = null;
        await c.Vm.ReessayerCommand.ExecuteAsync(null);

        Assert.False(c.Vm.ChargementEchoue);
        Assert.True(c.Vm.PeutDefinir);
    }

    // ---------- Droits ----------

    [Fact]
    public async Task Sans_les_permissions_la_carte_est_en_lecture_seule_et_l_assistant_refuse_de_s_ouvrir()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);
        var c = await CreerAsync();

        Assert.False(c.Vm.EstAutorise);
        Assert.True(c.Vm.EstEnLectureSeule);
        Assert.False(c.Vm.PeutDefinir);

        await c.Vm.OuvrirAssistantCommand.ExecuteAsync(null);

        Assert.Equal(0, c.Modal.NombreOuvertures);
        Assert.Equal("Seul un administrateur peut prendre ces décisions. Demandez-lui de le faire.", c.Vm.MessageErreur);
    }

    [Fact]
    public async Task Une_seule_permission_manquante_suffit_a_passer_en_lecture_seule()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Quasi-admin",
            [CodesPermission.EtablissementModifier, CodesPermission.EtablissementCycleCreer]);
        var c = await CreerAsync();

        Assert.False(c.Vm.EstAutorise);
    }

    [Fact]
    public async Task L_administrateur_peut_definir()
    {
        ConnecterAdministrateur();
        var c = await CreerAsync();

        Assert.True(c.Vm.EstAutorise);
        Assert.False(c.Vm.EstEnLectureSeule);
        Assert.True(c.Vm.PeutDefinir);
    }

    // ---------- Assistant ----------

    [Fact]
    public async Task L_assistant_ne_propose_que_les_decisions_pas_encore_prises()
    {
        ConnecterAdministrateur();
        var c = await CreerAsync((etab, types, cycles) =>
        {
            etab.Etablissement = etab.Etablissement with { NumeroAgrement = "AG-1" };
            cycles.Preactiver(CycleApi.Primaire);
            types.Preactiver(TypeEnseignementApi.General);
        });

        await c.Vm.OuvrirAssistantCommand.ExecuteAsync(null);

        var assistant = Assert.IsType<ActivationDefinitiveViewModel>(c.Modal.DerniereModale);
        Assert.Null(assistant.OptionAgrement);
        Assert.Equal(new[] { "Jardin d'enfants", "Collège", "Lycée" }, assistant.OptionsCycles.Select(x => x.Libelle));
        Assert.Empty(assistant.OptionsTypes); // Travail 8 : école déjà générale, plus de second type proposé
        Assert.Equal(0, assistant.NombreSelectionnees);
    }

    [Fact]
    public async Task Le_bouton_d_une_ligne_ouvre_l_assistant_avec_cette_decision_deja_cochee()
    {
        ConnecterAdministrateur();
        var c = await CreerAsync();
        var college = c.Vm.Cycles.Single(x => x.Cycle == CycleApi.College);

        await c.Vm.OuvrirAssistantCommand.ExecuteAsync(college);

        var assistant = Assert.IsType<ActivationDefinitiveViewModel>(c.Modal.DerniereModale);
        Assert.Same(college, Assert.Single(assistant.Selectionnees));
    }

    [Fact]
    public async Task Annuler_l_assistant_ne_change_rien_ni_n_affiche_aucun_message()
    {
        ConnecterAdministrateur();
        var c = await CreerAsync();
        var lecturesAvant = c.Etab.NombreLectures;
        c.Modal.Resultat = null;

        await c.Vm.OuvrirAssistantCommand.ExecuteAsync(null);

        Assert.Null(c.Vm.MessageSucces);
        Assert.Null(c.Vm.MessageErreur);
        Assert.Equal(lecturesAvant, c.Etab.NombreLectures);
    }

    [Fact]
    public async Task Apres_des_decisions_reussies_la_carte_relit_l_etat_et_confirme_qu_elles_sont_definitives()
    {
        ConnecterAdministrateur();
        var c = await CreerAsync();
        c.Cycles.Preactiver(CycleApi.College); // ce que l'assistant aurait écrit en base
        c.Modal.Resultat = new ResultatActivationDefinitive(1, 0);

        await c.Vm.OuvrirAssistantCommand.ExecuteAsync(null);

        Assert.Equal("La décision a été enregistrée. Elle est définitive.", c.Vm.MessageSucces);
        Assert.Null(c.Vm.MessageErreur);
        Assert.True(c.Vm.Cycles.Single(x => x.Cycle == CycleApi.College).EstDefinie);
    }

    [Fact]
    public async Task Plusieurs_decisions_reussies_donnent_un_message_au_pluriel()
    {
        ConnecterAdministrateur();
        var c = await CreerAsync();
        c.Modal.Resultat = new ResultatActivationDefinitive(3, 0);

        await c.Vm.OuvrirAssistantCommand.ExecuteAsync(null);

        Assert.Equal("Les 3 décisions ont été enregistrées. Elles sont définitives.", c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Un_bilan_partiel_est_signale_comme_une_erreur_qui_n_a_rien_modifie_pour_les_echecs()
    {
        ConnecterAdministrateur();
        var c = await CreerAsync();
        c.Modal.Resultat = new ResultatActivationDefinitive(2, 1);

        await c.Vm.OuvrirAssistantCommand.ExecuteAsync(null);

        Assert.Null(c.Vm.MessageSucces);
        Assert.Contains("2 décision(s) enregistrée(s), 1 en échec", c.Vm.MessageErreur);
        Assert.Contains("n'ont rien modifié", c.Vm.MessageErreur);
    }

    [Fact]
    public async Task Un_echec_complet_dit_que_rien_n_a_ete_modifie_et_que_l_on_peut_reessayer()
    {
        ConnecterAdministrateur();
        var c = await CreerAsync();
        c.Modal.Resultat = new ResultatActivationDefinitive(0, 2);

        await c.Vm.OuvrirAssistantCommand.ExecuteAsync(null);

        Assert.Equal("Aucune décision n'a pu être enregistrée. Rien n'a été modifié. Vous pouvez réessayer.", c.Vm.MessageErreur);
    }

    [Fact]
    public async Task Une_autre_modale_deja_ouverte_ne_fait_pas_planter_la_carte()
    {
        ConnecterAdministrateur();
        var c = await CreerAsync();
        c.Modal.Echec = new InvalidOperationException("Une modal est déjà active — impossible d'en ouvrir une deuxième.");

        await c.Vm.OuvrirAssistantCommand.ExecuteAsync(null);

        Assert.Null(c.Vm.MessageErreur);
        Assert.Null(c.Vm.MessageSucces);
    }
}
