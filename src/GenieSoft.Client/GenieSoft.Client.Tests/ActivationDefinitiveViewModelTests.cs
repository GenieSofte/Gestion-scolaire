using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre l'assistant de décisions définitives (RAPPORT.md §93) : étapes, validations, ré-authentification par mot
/// de passe, exécution option par option et messages propres à chaque option.</summary>
public class ActivationDefinitiveViewModelTests
{
    private sealed class Banc
    {
        public FauxEtablissement Etab { get; } = new();
        public FauxTypesEnseignement Types { get; } = new();
        public FauxCycles Cycles { get; } = new();
        public FauxReverification Reverif { get; } = new();
        public List<DecisionDefinitive> Disponibles { get; } = [];
        public ActivationDefinitiveViewModel Vm { get; private set; } = null!;
        public ResultatActivationDefinitive? Ferme { get; private set; }
        public bool FermetureAppelee { get; private set; }

        public DecisionDefinitive Agrement { get; } = new(CategorieDecision.NumeroAgrement, "Numéro d'agrément", "d", "Conséquence agrément.");
        public DecisionDefinitive Primaire { get; } = new(CategorieDecision.Cycle, "Primaire", "d", "Conséquence cycle.", cycle: CycleApi.Primaire);
        public DecisionDefinitive College { get; } = new(CategorieDecision.Cycle, "Collège", "d", "Conséquence cycle.", cycle: CycleApi.College);
        public DecisionDefinitive General { get; } = new(CategorieDecision.TypeEnseignement, "Général", "d", "Conséquence type.", typeEnseignement: TypeEnseignementApi.General);
        public DecisionDefinitive Professionnel { get; } = new(CategorieDecision.TypeEnseignement, "Professionnel", "d", "Conséquence type.", typeEnseignement: TypeEnseignementApi.Professionnel);

        public Banc(bool avecAgrement = true)
        {
            if (avecAgrement) Disponibles.Add(Agrement);
            Disponibles.AddRange([Primaire, College, General, Professionnel]);
            Vm = new ActivationDefinitiveViewModel(Disponibles, null, Etab, Cycles, Types, Reverif);
            Vm.Rattacher(resultat => { FermetureAppelee = true; Ferme = resultat; });
        }

        /// <summary>Coche des options, avance jusqu'à la confirmation et saisit mot de passe + case de compréhension.</summary>
        public void JusquALaConfirmation(params DecisionDefinitive[] aCocher)
        {
            foreach (var option in aCocher)
            {
                option.EstSelectionnee = true;
                if (option.ANecessiteSaisie)
                {
                    option.Valeur = "MEP/A-2019-00214";
                    option.ValeurConfirmation = "MEP/A-2019-00214";
                }
            }

            Vm.SuivantCommand.Execute(null);
            Vm.SuivantCommand.Execute(null);
            Vm.MotDePasse = "MotDePasse123!";
            Vm.ConsentementDonne = true;
        }
    }

    // ---------- Étape « Choix » ----------

    [Fact]
    public void On_ne_peut_pas_continuer_sans_avoir_coche_au_moins_une_decision()
    {
        var banc = new Banc();

        Assert.True(banc.Vm.EstEtapeChoix);
        Assert.True(banc.Vm.AucuneSelection);
        Assert.False(banc.Vm.SuivantCommand.CanExecute(null));
        Assert.Equal("Continuer", banc.Vm.TexteContinuer);
    }

    [Fact]
    public void Cocher_des_decisions_active_Continuer_et_le_libelle_compte_les_decisions()
    {
        var banc = new Banc();

        banc.College.EstSelectionnee = true;
        Assert.True(banc.Vm.SuivantCommand.CanExecute(null));
        Assert.Equal("Continuer (1 décision)", banc.Vm.TexteContinuer);

        banc.General.EstSelectionnee = true;
        Assert.Equal("Continuer (2 décisions)", banc.Vm.TexteContinuer);
        Assert.Equal(2, banc.Vm.NombreSelectionnees);
    }

    [Fact]
    public void La_preselection_d_une_ligne_coche_deja_cette_decision_et_les_autres_restent_decochees()
    {
        var banc = new Banc();
        var vm = new ActivationDefinitiveViewModel(banc.Disponibles, banc.College, banc.Etab, banc.Cycles, banc.Types, banc.Reverif);

        Assert.Equal(1, vm.NombreSelectionnees);
        Assert.True(banc.College.EstSelectionnee);
        Assert.False(banc.Primaire.EstSelectionnee);
    }

    [Fact]
    public void Chaque_ouverture_de_l_assistant_repart_de_zero_meme_avec_des_options_cochees_avant()
    {
        var banc = new Banc();
        banc.Primaire.EstSelectionnee = true;
        banc.Agrement.Valeur = "ancien";

        var vm = new ActivationDefinitiveViewModel(banc.Disponibles, null, banc.Etab, banc.Cycles, banc.Types, banc.Reverif);

        Assert.Equal(0, vm.NombreSelectionnees);
        Assert.Equal(string.Empty, banc.Agrement.Valeur);
    }

    [Fact]
    public void Un_numero_d_agrement_vide_est_refuse_a_l_etape_choix()
    {
        var banc = new Banc();
        banc.Agrement.EstSelectionnee = true;

        banc.Vm.SuivantCommand.Execute(null);

        Assert.True(banc.Vm.EstEtapeChoix);
        Assert.Equal("Saisissez le numéro d'agrément.", banc.Agrement.ErreurSaisie);
    }

    [Fact]
    public void Un_numero_d_agrement_trop_long_est_refuse()
    {
        var banc = new Banc();
        banc.Agrement.EstSelectionnee = true;
        banc.Agrement.Valeur = new string('A', 101);
        banc.Agrement.ValeurConfirmation = new string('A', 101);

        banc.Vm.SuivantCommand.Execute(null);

        Assert.True(banc.Vm.EstEtapeChoix);
        Assert.Equal("Le numéro d'agrément ne peut pas dépasser 100 caractères.", banc.Agrement.ErreurSaisie);
    }

    [Fact]
    public void La_ressaisie_du_numero_d_agrement_doit_etre_identique_car_une_faute_est_irreversible()
    {
        var banc = new Banc();
        banc.Agrement.EstSelectionnee = true;
        banc.Agrement.Valeur = "MEP/A-2019-00214";
        banc.Agrement.ValeurConfirmation = "MEP/A-2019-00241";

        banc.Vm.SuivantCommand.Execute(null);

        Assert.True(banc.Vm.EstEtapeChoix);
        // L'erreur s'affiche sous le SECOND champ, celui que l'on doit refaire — pas sous le premier, qui est correct.
        Assert.StartsWith("Les deux saisies ne sont pas identiques.", banc.Agrement.ErreurConfirmationSaisie);
        Assert.Null(banc.Agrement.ErreurSaisie);
    }

    [Fact]
    public void Un_agrement_non_coche_n_est_pas_valide_meme_si_des_champs_sont_vides()
    {
        var banc = new Banc();
        banc.College.EstSelectionnee = true;

        banc.Vm.SuivantCommand.Execute(null);

        Assert.True(banc.Vm.EstEtapeRecapitulatif);
        Assert.Null(banc.Agrement.ErreurSaisie);
        Assert.Null(banc.Agrement.ErreurConfirmationSaisie);
    }

    // ---------- Étape « Récapitulatif » ----------

    [Fact]
    public void Travail8_cocher_un_type_d_enseignement_decoche_l_autre()
    {
        var banc = new Banc();

        banc.General.EstSelectionnee = true;
        banc.Professionnel.EstSelectionnee = true;

        Assert.True(banc.Professionnel.EstSelectionnee);
        Assert.False(banc.General.EstSelectionnee);
        Assert.Equal(1, banc.Vm.NombreSelectionnees);
    }

    [Theory]
    [InlineData(new[] { TypeEnseignementApi.General }, TypeEnseignementApi.General)]
    [InlineData(new[] { TypeEnseignementApi.Professionnel, TypeEnseignementApi.Professionnel }, TypeEnseignementApi.Professionnel)]
    [InlineData(new[] { TypeEnseignementApi.General, TypeEnseignementApi.Professionnel }, null)]
    [InlineData(new TypeEnseignementApi[0], null)]
    public void Travail8_le_profil_n_existe_que_pour_un_type_unique(TypeEnseignementApi[] actifs, TypeEnseignementApi? attendu)
    {
        var profil = ProfilEnseignement.Deduire(actifs);

        Assert.Equal(attendu, profil);
        Assert.True(ProfilEnseignement.Concerne(profil, profil ?? TypeEnseignementApi.General));
        if (profil is { } p)
            Assert.False(ProfilEnseignement.Concerne(p, p == TypeEnseignementApi.General ? TypeEnseignementApi.Professionnel : TypeEnseignementApi.General));
    }

    [Fact]
    public void Le_recapitulatif_liste_exactement_ce_qui_sera_fait_avec_ses_consequences()
    {
        var banc = new Banc();
        banc.Agrement.EstSelectionnee = true;
        banc.Agrement.Valeur = "AG-77";
        banc.Agrement.ValeurConfirmation = "AG-77";
        banc.College.EstSelectionnee = true;
        banc.Professionnel.EstSelectionnee = true;

        banc.Vm.SuivantCommand.Execute(null);

        Assert.True(banc.Vm.EstEtapeRecapitulatif);
        Assert.Equal(
            new[]
            {
                "Numéro d'agrément : « AG-77 »",
                "Activer le cycle « Collège »",
                "Activer le type d'enseignement « Professionnel »",
            },
            banc.Vm.LignesRecapitulatif.Select(l => l.Titre));
        Assert.All(banc.Vm.LignesRecapitulatif, l => Assert.False(string.IsNullOrWhiteSpace(l.Detail)));
    }

    [Fact]
    public void Retour_ramene_a_l_etape_precedente_sans_rien_executer()
    {
        var banc = new Banc();
        banc.College.EstSelectionnee = true;
        banc.Vm.SuivantCommand.Execute(null);

        banc.Vm.RetourCommand.Execute(null);

        Assert.True(banc.Vm.EstEtapeChoix);
        Assert.Empty(banc.Cycles.Activations);
    }

    // ---------- Étape « Confirmation » ----------

    [Fact]
    public void La_confirmation_exige_le_mot_de_passe_ET_la_case_de_comprehension()
    {
        var banc = new Banc();
        banc.College.EstSelectionnee = true;
        banc.Vm.SuivantCommand.Execute(null);
        banc.Vm.SuivantCommand.Execute(null);
        Assert.True(banc.Vm.EstEtapeConfirmation);
        Assert.False(banc.Vm.ConfirmerCommand.CanExecute(null));

        banc.Vm.MotDePasse = "secret";
        Assert.False(banc.Vm.ConfirmerCommand.CanExecute(null));

        banc.Vm.ConsentementDonne = true;
        Assert.True(banc.Vm.ConfirmerCommand.CanExecute(null));

        banc.Vm.MotDePasse = string.Empty;
        Assert.False(banc.Vm.ConfirmerCommand.CanExecute(null));
    }

    [Fact]
    public void Revenir_en_arriere_efface_le_mot_de_passe_et_la_comprehension()
    {
        var banc = new Banc();
        banc.JusquALaConfirmation(banc.College);

        banc.Vm.RetourCommand.Execute(null);

        Assert.True(banc.Vm.EstEtapeRecapitulatif);
        Assert.Equal(string.Empty, banc.Vm.MotDePasse);
        Assert.False(banc.Vm.ConsentementDonne);
    }

    [Fact]
    public void Le_mot_de_passe_peut_etre_affiche_ou_masque()
    {
        var banc = new Banc();
        Assert.False(banc.Vm.MotDePasseVisible);

        banc.Vm.BasculerVisibiliteMotDePasseCommand.Execute(null);
        Assert.True(banc.Vm.MotDePasseVisible);

        banc.Vm.BasculerVisibiliteMotDePasseCommand.Execute(null);
        Assert.False(banc.Vm.MotDePasseVisible);
    }

    // ---------- Ré-authentification ----------

    [Fact]
    public async Task Un_mot_de_passe_incorrect_n_execute_rien_et_dit_combien_d_essais_restent()
    {
        var banc = new Banc();
        banc.Reverif.Repondre(new ResultatReverification(StatutReverification.MotDePasseIncorrect, 4));
        banc.JusquALaConfirmation(banc.College);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.True(banc.Vm.EstEtapeConfirmation);
        Assert.Equal("Mot de passe incorrect. Il vous reste 4 essais.", banc.Vm.MessageMotDePasse);
        Assert.Equal(string.Empty, banc.Vm.MotDePasse);
        Assert.Empty(banc.Cycles.Activations);
    }

    [Fact]
    public async Task Au_dernier_essai_le_message_previent_du_verrouillage_a_venir()
    {
        var banc = new Banc();
        banc.Reverif.Repondre(new ResultatReverification(StatutReverification.MotDePasseIncorrect, 1));
        banc.JusquALaConfirmation(banc.College);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("Mot de passe incorrect. Il vous reste 1 essai avant le verrouillage de votre compte.", banc.Vm.MessageMotDePasse);
    }

    [Fact]
    public async Task Un_compte_verrouille_interdit_la_confirmation_et_indique_l_heure_de_fin()
    {
        var banc = new Banc();
        banc.Reverif.Repondre(new ResultatReverification(StatutReverification.CompteVerrouille, 0, DateTime.UtcNow.AddMinutes(15)));
        banc.JusquALaConfirmation(banc.College);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.True(banc.Vm.EstVerrouille);
        Assert.StartsWith("Trop d'essais. Par sécurité, votre compte est verrouillé jusqu'à ", banc.Vm.MessageMotDePasse);
        Assert.EndsWith("Aucune décision n'a été prise.", banc.Vm.MessageMotDePasse);
        Assert.Empty(banc.Cycles.Activations);

        banc.Vm.MotDePasse = "autre";
        banc.Vm.ConsentementDonne = true;
        Assert.False(banc.Vm.ConfirmerCommand.CanExecute(null));
    }

    [Fact]
    public async Task Une_verification_impossible_sur_ce_poste_n_est_pas_comptee_comme_un_mot_de_passe_faux()
    {
        var banc = new Banc();
        banc.Reverif.Repondre(new ResultatReverification(StatutReverification.Indisponible));
        banc.JusquALaConfirmation(banc.College);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.StartsWith("Impossible de vérifier votre mot de passe sur ce poste pour le moment.", banc.Vm.MessageMotDePasse);
        Assert.Contains("Lancez une synchronisation", banc.Vm.MessageMotDePasse);
        Assert.False(banc.Vm.EstVerrouille);
        Assert.Empty(banc.Cycles.Activations);
    }

    [Fact]
    public async Task Une_panne_de_la_verification_n_expose_aucun_detail_technique()
    {
        var banc = new Banc();
        banc.Reverif.Echec = new InvalidOperationException("SQLite Error 14: unable to open database file");
        banc.JusquALaConfirmation(banc.College);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.DoesNotContain("SQLite", banc.Vm.MessageMotDePasse);
        Assert.Empty(banc.Cycles.Activations);
    }

    [Fact]
    public async Task Une_nouvelle_frappe_efface_le_reproche_precedent_sur_le_mot_de_passe()
    {
        var banc = new Banc();
        banc.Reverif.Repondre(new ResultatReverification(StatutReverification.MotDePasseIncorrect, 4));
        banc.JusquALaConfirmation(banc.College);
        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);
        Assert.NotNull(banc.Vm.MessageMotDePasse);

        banc.Vm.MotDePasse = "x";

        Assert.Null(banc.Vm.MessageMotDePasse);
    }

    // ---------- Exécution ----------

    [Fact]
    public async Task Avec_un_mot_de_passe_valide_les_decisions_sont_prises_dans_l_ordre_agrement_cycles_puis_types()
    {
        var banc = new Banc();
        banc.JusquALaConfirmation(banc.Professionnel, banc.College, banc.Agrement, banc.Primaire);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.True(banc.Vm.EstEtapeResultat);
        Assert.Equal(new[] { CycleApi.Primaire, CycleApi.College }, banc.Cycles.Activations);
        Assert.Equal(new[] { TypeEnseignementApi.Professionnel }, banc.Types.Activations);
        var ecriture = Assert.Single(banc.Etab.Modifications);
        Assert.Equal("MEP/A-2019-00214", ecriture.NumeroAgrement);
        Assert.Equal(new[] { "Numéro d'agrément", "Primaire", "Collège", "Professionnel" }, banc.Vm.Resultats.Select(r => r.Libelle));
        Assert.Equal("MotDePasse123!", Assert.Single(banc.Reverif.MotsDePasseRecus));
    }

    [Fact]
    public async Task Le_mot_de_passe_ne_reste_pas_en_memoire_apres_son_usage()
    {
        var banc = new Banc();
        banc.JusquALaConfirmation(banc.College);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal(string.Empty, banc.Vm.MotDePasse);
    }

    [Fact]
    public async Task Le_numero_d_agrement_ne_modifie_que_lui_et_reprend_tous_les_autres_champs_tels_qu_enregistres()
    {
        var banc = new Banc();
        banc.Etab.Etablissement = banc.Etab.Etablissement with { LogoUrl = "data:image/png;base64,AAAA", Region = "Dosso" };
        banc.JusquALaConfirmation(banc.Agrement);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        var e = banc.Etab.Etablissement;
        var ecriture = Assert.Single(banc.Etab.Modifications);
        Assert.Equal(e.Nom, ecriture.Nom);
        Assert.Equal("Dosso", ecriture.Region);
        Assert.Equal("data:image/png;base64,AAAA", ecriture.LogoUrl);
        Assert.Equal("Niamey", ecriture.Ville);
        Assert.Equal("Amadou Sahel", ecriture.NomSignataire);
        Assert.Equal("MEP/A-2019-00214", ecriture.NumeroAgrement);
    }

    [Fact]
    public async Task Chaque_option_reussie_a_son_propre_message_de_succes_qui_rappelle_le_caractere_definitif()
    {
        var banc = new Banc();
        banc.JusquALaConfirmation(banc.College, banc.General, banc.Agrement);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("Le numéro d'agrément « MEP/A-2019-00214 » est enregistré. Il ne pourra plus être modifié.", banc.Agrement.MessageResultat);
        Assert.Equal("Le cycle « Collège » est maintenant actif. Cette décision est définitive.", banc.College.MessageResultat);
        Assert.Equal("Le type d'enseignement « Général » est maintenant actif. Cette décision est définitive.", banc.General.MessageResultat);
        Assert.All(new[] { banc.Agrement, banc.College, banc.General }, o => Assert.True(o.ResultatEstSucces));
        Assert.Equal("success", banc.Vm.ClasseBilan);
        Assert.Equal("Toutes les décisions ont été enregistrées", banc.Vm.TitreBilan);
        Assert.True(banc.Vm.BilanEstSucces);
    }

    [Fact]
    public async Task Une_seule_decision_reussie_a_un_titre_de_bilan_au_singulier()
    {
        var banc = new Banc();
        banc.JusquALaConfirmation(banc.College);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("La décision a été enregistrée", banc.Vm.TitreBilan);
    }

    [Fact]
    public async Task L_echec_d_une_option_n_empeche_pas_les_autres_et_chacune_a_son_message()
    {
        var banc = new Banc();
        banc.Types.EchecActivation = new DomainException("Seul un administrateur peut activer un type d'enseignement. Demandez-lui de le faire.");
        banc.JusquALaConfirmation(banc.College, banc.Professionnel);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.True(banc.College.ResultatEstSucces);
        Assert.True(banc.Professionnel.ResultatEstEchec);
        Assert.Equal(
            "Le type d'enseignement « Professionnel » n'a pas pu être activé : Seul un administrateur peut activer un type d'enseignement. Demandez-lui de le faire. Rien n'a été modifié pour ce type.",
            banc.Professionnel.MessageResultat);
        Assert.Equal("warn", banc.Vm.ClasseBilan);
        Assert.True(banc.Vm.BilanEstPartiel);
        Assert.Equal("Certaines décisions n'ont pas pu être enregistrées", banc.Vm.TitreBilan);
    }

    [Fact]
    public async Task Si_tout_echoue_le_bilan_est_un_echec_complet()
    {
        var banc = new Banc();
        banc.Cycles.EchecActivation = new DomainException("Refusé.");
        banc.JusquALaConfirmation(banc.College, banc.Primaire);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("danger", banc.Vm.ClasseBilan);
        Assert.True(banc.Vm.BilanEstEchec);
        Assert.Equal("Aucune décision n'a pu être enregistrée", banc.Vm.TitreBilan);
        Assert.All(new[] { banc.College, banc.Primaire }, o => Assert.True(o.ResultatEstEchec));
    }

    [Fact]
    public async Task Un_echec_inattendu_ne_laisse_fuiter_aucun_detail_technique_dans_le_message_de_l_option()
    {
        var banc = new Banc();
        banc.Cycles.EchecActivation = new InvalidOperationException("SQLite Error 5: 'database is locked' at GenieSoft.Client.Data");
        banc.JusquALaConfirmation(banc.College);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.StartsWith("Le cycle « Collège » n'a pas pu être activé :", banc.College.MessageResultat);
        Assert.DoesNotContain("SQLite", banc.College.MessageResultat);
        Assert.DoesNotContain("GenieSoft.Client.Data", banc.College.MessageResultat);
        Assert.EndsWith("Rien n'a été modifié pour ce cycle.", banc.College.MessageResultat);
    }

    [Fact]
    public async Task Un_cycle_deja_actif_n_est_pas_reactive_et_le_dit_sans_echec()
    {
        var banc = new Banc();
        banc.Cycles.Preactiver(CycleApi.College);
        banc.JusquALaConfirmation(banc.College);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Empty(banc.Cycles.Activations);
        Assert.True(banc.College.ResultatEstSucces);
        Assert.Equal("Le cycle « Collège » était déjà actif : rien n'a été modifié.", banc.College.MessageResultat);
    }

    [Fact]
    public async Task Un_type_deja_actif_n_est_pas_reactive_et_le_dit_sans_echec()
    {
        var banc = new Banc();
        banc.Types.Preactiver(TypeEnseignementApi.General);
        banc.JusquALaConfirmation(banc.General);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Empty(banc.Types.Activations);
        Assert.Equal("Le type d'enseignement « Général » était déjà actif : rien n'a été modifié.", banc.General.MessageResultat);
    }

    [Fact]
    public async Task Un_agrement_deja_defini_differemment_est_refuse_et_rien_n_est_ecrit()
    {
        var banc = new Banc();
        banc.Etab.Etablissement = banc.Etab.Etablissement with { NumeroAgrement = "AUTRE-NUMERO" };
        banc.JusquALaConfirmation(banc.Agrement);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Empty(banc.Etab.Modifications);
        Assert.True(banc.Agrement.ResultatEstEchec);
        Assert.Contains("déjà défini", banc.Agrement.MessageResultat);
        Assert.Contains("« AUTRE-NUMERO »", banc.Agrement.MessageResultat);
        Assert.EndsWith("Rien n'a été modifié.", banc.Agrement.MessageResultat);
    }

    [Fact]
    public async Task Un_agrement_deja_defini_a_l_identique_n_est_pas_un_echec()
    {
        var banc = new Banc();
        banc.Etab.Etablissement = banc.Etab.Etablissement with { NumeroAgrement = "MEP/A-2019-00214" };
        banc.JusquALaConfirmation(banc.Agrement);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Empty(banc.Etab.Modifications);
        Assert.True(banc.Agrement.ResultatEstSucces);
    }

    [Fact]
    public async Task Un_refus_d_ecriture_de_l_agrement_est_explique_avec_son_motif()
    {
        var banc = new Banc();
        banc.Etab.EchecEcriture = new DomainException("Le numéro d'agrément est déjà défini et ne peut plus être modifié.");
        banc.JusquALaConfirmation(banc.Agrement);

        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal(
            "Le numéro d'agrément n'a pas pu être enregistré : Le numéro d'agrément est déjà défini et ne peut plus être modifié. Rien n'a été modifié.",
            banc.Agrement.MessageResultat);
    }

    // ---------- Fermeture ----------

    [Fact]
    public void Annuler_avant_l_execution_ferme_sans_resultat_et_sans_rien_faire()
    {
        var banc = new Banc();
        banc.College.EstSelectionnee = true;

        banc.Vm.AnnulerCommand.Execute(null);

        Assert.True(banc.FermetureAppelee);
        Assert.Null(banc.Ferme);
        Assert.Empty(banc.Cycles.Activations);
    }

    [Fact]
    public async Task Terminer_ferme_en_renvoyant_le_bilan_a_la_carte()
    {
        var banc = new Banc();
        banc.Types.EchecActivation = new DomainException("Refusé.");
        banc.JusquALaConfirmation(banc.College, banc.General);
        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        banc.Vm.TerminerCommand.Execute(null);

        Assert.True(banc.FermetureAppelee);
        Assert.Equal(new ResultatActivationDefinitive(1, 1), banc.Ferme);
    }

    [Fact]
    public async Task Echap_a_l_etape_resultat_equivaut_a_terminer_pour_que_la_carte_relise_l_etat()
    {
        var banc = new Banc();
        banc.JusquALaConfirmation(banc.College);
        await banc.Vm.ConfirmerCommand.ExecuteAsync(null);

        banc.Vm.AnnulerCommand.Execute(null);

        Assert.Equal(new ResultatActivationDefinitive(1, 0), banc.Ferme);
    }

    [Fact]
    public void Les_boutons_affiches_dependent_de_l_etape()
    {
        var banc = new Banc();
        Assert.True(banc.Vm.AfficherAnnuler);
        Assert.True(banc.Vm.AfficherContinuer);
        Assert.False(banc.Vm.AfficherRetour);

        banc.College.EstSelectionnee = true;
        banc.Vm.SuivantCommand.Execute(null);
        Assert.True(banc.Vm.AfficherRetour);
        Assert.True(banc.Vm.AfficherContinuer);

        banc.Vm.SuivantCommand.Execute(null);
        Assert.True(banc.Vm.AfficherRetour);
        Assert.False(banc.Vm.AfficherContinuer);
    }

    [Fact]
    public void Le_titre_et_le_numero_d_etape_suivent_la_progression()
    {
        var banc = new Banc();
        Assert.Equal("Étape 1 sur 3", banc.Vm.TexteEtape);
        Assert.Equal("Que voulez-vous définir ?", banc.Vm.TitreEtape);

        banc.College.EstSelectionnee = true;
        banc.Vm.SuivantCommand.Execute(null);
        Assert.Equal("Étape 2 sur 3", banc.Vm.TexteEtape);
        Assert.Equal("Vérifiez avant de continuer", banc.Vm.TitreEtape);

        banc.Vm.SuivantCommand.Execute(null);
        Assert.Equal("Étape 3 sur 3", banc.Vm.TexteEtape);
        Assert.Equal("Confirmez avec votre mot de passe", banc.Vm.TitreEtape);
    }

    [Fact]
    public void Sans_numero_d_agrement_a_definir_l_option_n_apparait_pas()
    {
        var banc = new Banc(avecAgrement: false);

        Assert.False(banc.Vm.AOptionAgrement);
        Assert.Null(banc.Vm.OptionAgrement);
        Assert.True(banc.Vm.AOptionsCycles);
        Assert.True(banc.Vm.AOptionsTypes);
    }
}
