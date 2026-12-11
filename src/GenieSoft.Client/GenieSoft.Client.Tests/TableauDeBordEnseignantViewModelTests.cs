using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;
using static GenieSoft.Client.Tests.FicheEnseignantFabrique;

namespace GenieSoft.Client.Tests;

/// <summary>Tableau de bord d'un enseignant (RAPPORT.md §107 audit, §108 implémentation) : la vue d'un enseignant PAR l'administration, lue PAR enseignant et PAR année, avec des panneaux qui se
/// chargent, se vident ou échouent indépendamment, des chiffres qui ne mentent pas (« — » quand la lecture a échoué, jamais un faux zéro) et une horloge unique.</summary>
[Collection("État applicatif statique séquentiel")]
public class TableauDeBordEnseignantViewModelTests
{
    private static ClasseApiDto Classe(Guid id, string nom) =>
        new(id, nom, Guid.NewGuid(), null, AnneeEnCours.Id, 40, CycleApi.College, TypeEnseignementApi.General, "12");

    /// <summary>Session ouverte, enseignant transmis, lecture initiale terminée.</summary>
    private static async Task<(TableauDeBordEnseignantViewModel Vm, FauxServiceFicheEnseignant Service, IdentiteEnseignant Identite)> CreerAsync(
        Action<FauxServiceFicheEnseignant>? preparer = null, FausseClasseRepositoryFiche? classes = null, DateTime? maintenant = null)
    {
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        var identite = Identite();
        var service = new FauxServiceFicheEnseignant { Identite = identite, Annees = [AnneeEnCours, AnneePrecedente] };
        preparer?.Invoke(service);
        ContexteTableauDeBordEnseignant.Prochain = Ligne(identite);
        var vm = new TableauDeBordEnseignantViewModel(service, classes ?? new FausseClasseRepositoryFiche(), () => maintenant ?? Maintenant);
        await vm.ChargementInitial;
        return (vm, service, identite);
    }

    // ----- Identité de l'écran -----

    [Fact]
    public async Task Le_titre_dit_de_qui_il_s_agit_et_l_ecran_est_une_vue_d_administration_pas_un_salut()
    {
        try
        {
            var (vm, _, _) = await CreerAsync();

            Assert.Equal("Tableau de bord · Zeinabou Moussa", vm.Titre);
            Assert.True(vm.TableauAffichable);
            Assert.Null(ContexteTableauDeBordEnseignant.Prochain);
            Assert.Equal("Complexe Scolaire Le Sahel · Année 2026-2027", vm.EtablissementEtAnneeAffiche);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Sans_enseignant_transmis_l_ecran_n_invente_aucune_identite_et_propose_le_retour()
    {
        try
        {
            SessionUtilisateur.Fermer();
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            ContexteTableauDeBordEnseignant.Prochain = null;

            var vm = new TableauDeBordEnseignantViewModel(new FauxServiceFicheEnseignant(), new FausseClasseRepositoryFiche(), () => Maintenant);
            await vm.ChargementInitial;

            Assert.Equal("Tableau de bord · Enseignant", vm.Titre);
            Assert.False(vm.TableauAffichable);
            Assert.Equal("Aucun enseignant n'est sélectionné. Ouvrez le tableau de bord depuis la fiche d'un enseignant.", vm.ErreurIdentite);
            Assert.False(vm.EstChargement);

            string? demande = null;
            vm.NavigationDemandee += (_, cle) => demande = cle;
            vm.RetourListeCommand.Execute(null);
            Assert.Equal("enseignants", demande);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Une_session_fermee_donne_un_message_clair_et_ne_lit_rien()
    {
        try
        {
            var identite = Identite();
            ContexteTableauDeBordEnseignant.Prochain = Ligne(identite);
            SessionUtilisateur.Fermer();
            var service = new FauxServiceFicheEnseignant { Identite = identite };

            var vm = new TableauDeBordEnseignantViewModel(service, new FausseClasseRepositoryFiche(), () => Maintenant);
            await vm.ChargementInitial;

            Assert.Equal("Votre session n'est plus ouverte. Reconnectez-vous pour consulter ce tableau de bord.", vm.ErreurIdentite);
            Assert.Empty(service.Appels);
        }
        finally { Nettoyer(); }
    }

    // ----- Année -----

    [Fact]
    public async Task L_annee_en_cours_est_choisie_par_defaut_et_ses_donnees_seules_sont_lues()
    {
        try
        {
            var (vm, service, _) = await CreerAsync();

            Assert.Equal(AnneeEnCours.Id, vm.AnneeSelectionnee!.Id);
            Assert.True(vm.AnneeSelectionnee.EstEnCours);
            Assert.Equal(["2026-2027 (en cours)", "2025-2026"], vm.Annees.Select(a => a.ToString()));
            Assert.Equal(AnneeEnCours.Id, service.DerniereAnneeAffectations);
            Assert.Equal(AnneeEnCours.Id, service.DerniereAnneeCreneaux);
            Assert.Equal([AnneeEnCours.Id], service.DernieresAnneesSignaux!.ToArray());
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Sans_annee_en_cours_la_plus_recente_est_choisie()
    {
        try
        {
            var (vm, _, _) = await CreerAsync(s => s.Annees = [AnneePrecedente]);

            Assert.Equal(AnneePrecedente.Id, vm.AnneeSelectionnee!.Id);
            Assert.False(vm.AnneeSelectionnee.EstEnCours);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Sans_aucune_annee_les_panneaux_le_disent_et_ne_lisent_jamais_toutes_les_annees()
    {
        try
        {
            var (vm, service, _) = await CreerAsync(s => s.Annees = []);

            Assert.False(vm.AUneAnnee);
            Assert.Equal(Guid.Empty, service.DerniereAnneeAffectations);
            Assert.True(vm.Classes.EstVide);
            Assert.Equal("Aucune année scolaire n'est configurée pour cet établissement.", vm.Classes.MessageVide);
            Assert.Equal("Complexe Scolaire Le Sahel", vm.EtablissementEtAnneeAffiche);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Changer_d_annee_relit_les_panneaux_pour_cette_annee_et_met_a_jour_l_en_tete()
    {
        try
        {
            var (vm, service, _) = await CreerAsync(s => s.Affectations =
            [
                Affectation("3ème A", "Mathématiques", AnneeEnCours, effectif: 30),
                Affectation("4ème A", "Mathématiques", AnneePrecedente, effectif: 25),
            ]);
            Assert.Equal("3ème A", vm.Classes.Donnees!.Single().Nom);

            vm.AnneeSelectionnee = vm.Annees.Single(a => a.Libelle == "2025-2026");
            await vm.ChargementAnnee;

            Assert.Equal(AnneePrecedente.Id, service.DerniereAnneeAffectations);
            Assert.Equal("4ème A", vm.Classes.Donnees!.Single().Nom);
            Assert.Equal("25", vm.ElevesValeur);
            Assert.Equal("Complexe Scolaire Le Sahel · Année 2025-2026", vm.EtablissementEtAnneeAffiche);
        }
        finally { Nettoyer(); }
    }

    // ----- Chiffres clés -----

    [Fact]
    public async Task Les_chiffres_comptent_les_classes_et_les_eleves_de_l_annee_sans_double_compte()
    {
        try
        {
            var classeId = Guid.NewGuid();
            var (vm, _, _) = await CreerAsync(s => s.Affectations =
            [
                Affectation("3ème A", "Mathématiques", AnneeEnCours, effectif: 32, classeId: classeId),
                Affectation("3ème A", "Physique", AnneeEnCours, effectif: 32, classeId: classeId),
                Affectation("4ème B", "Mathématiques", AnneeEnCours, effectif: 1),
            ]);

            Assert.Equal("2", vm.ClassesValeur);
            Assert.Equal("3ème A · 4ème B", vm.ClassesDetail);
            Assert.Equal("33", vm.ElevesValeur);
            Assert.Equal("32 en 3ème A · 1 en 4ème B", vm.ElevesDetail);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Sans_classe_les_chiffres_sont_zero_et_le_panneau_dit_pourquoi()
    {
        try
        {
            var (vm, _, _) = await CreerAsync();

            Assert.Equal("0", vm.ClassesValeur);
            Assert.True(vm.Classes.EstVide);
            Assert.Equal("Aucune classe n'est affectée à Zeinabou Moussa pour l'année 2026-2027.", vm.Classes.MessageVide);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Une_lecture_en_echec_donne_un_tiret_jamais_un_faux_zero_et_n_efface_pas_les_autres_panneaux()
    {
        try
        {
            var (vm, service, _) = await CreerAsync(s =>
            {
                s.Affectations = [Affectation("3ème A", "Mathématiques", AnneeEnCours)];
                s.Pannes.Add("Affectations");
            });

            Assert.True(vm.Classes.AErreur);
            Assert.Equal("Les classes de Zeinabou Moussa n'ont pas pu être chargées.", vm.Classes.MessageErreur);
            Assert.DoesNotContain("Panne simulée", vm.Classes.MessageErreur);
            Assert.Equal("—", vm.ClassesValeur);
            Assert.Equal("—", vm.ElevesValeur);
            Assert.Equal("Indisponible", vm.ClassesDetail);
            // Les autres panneaux et leurs chiffres restent exacts.
            Assert.True(vm.Planning.ADonnees);
            Assert.Equal("0", vm.CoursValeur);
            Assert.Equal("0", vm.AbsencesValeur);

            // « Réessayer » relit le panneau ET remet le chiffre à jour.
            service.Pannes.Clear();
            await vm.Classes.ReessayerCommand.ExecuteAsync(null);
            Assert.Equal("1", vm.ClassesValeur);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Les_cours_du_jour_viennent_de_l_horloge_injectee_et_marquent_en_cours_et_prochain()
    {
        try
        {
            var (vm, _, _) = await CreerAsync(s => s.Creneaux =
            [
                Creneau("3ème A", "Mathématiques", 2, "10:00", "11:00"),
                Creneau("4ème B", "Mathématiques", 2, "14:00", "15:00"),
                Creneau("3ème A", "Mathématiques", 5, "08:00", "09:00"),
            ]);

            Assert.Equal("2", vm.CoursValeur);
            Assert.Equal("Aujourd'hui · mardi", vm.CoursDetail);
            Assert.True(vm.Planning.Donnees!.Cours[0].EstEnCours);
            Assert.True(vm.Planning.Donnees.Cours[1].EstProchain);
            Assert.Equal("3 créneaux par semaine", vm.Planning.Donnees.Semaine);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Une_autre_annee_ne_presente_pas_ses_creneaux_comme_ceux_d_aujourd_hui()
    {
        try
        {
            var (vm, _, _) = await CreerAsync(s => s.Creneaux = [Creneau("3ème A", "Mathématiques", 2, "10:00", "11:00")]);

            vm.AnneeSelectionnee = vm.Annees.Single(a => a.Libelle == "2025-2026");
            await vm.ChargementAnnee;

            Assert.False(vm.Planning.Donnees!.ADesCours);
            Assert.Equal("—", vm.CoursValeur);
            Assert.Equal("Hors année en cours", vm.CoursDetail);
            Assert.Equal("Le détail du jour n'est affiché que pour l'année en cours.", vm.Planning.Donnees.Resume);
        }
        finally { Nettoyer(); }
    }

    // ----- Attention requise -----

    [Fact]
    public async Task L_attention_n_affiche_que_ce_qui_existe_et_les_absences_nomment_leurs_classes()
    {
        try
        {
            var (vm, _, _) = await CreerAsync(s =>
            {
                s.Signaux = new SignauxEnseignant(0, 0, 2, [new AbsenceClasse(Guid.NewGuid(), "3ème A", 3)]);
                s.Etablissement = new ContexteEtablissementEnseignant("Complexe Scolaire Le Sahel", 7);
            });

            Assert.Equal(2, vm.Attention.Donnees!.Count);
            Assert.Equal("3", vm.AbsencesValeur);
            Assert.Equal("3ème A · en attente de justification", vm.AbsencesDetail);
            var absences = vm.Attention.Donnees[0];
            Assert.Equal("3 absences ou retards en attente de justification", absences.Titre);
            Assert.Equal("3ème A (3) · délai de justification : 7 jours", absences.Detail);
            Assert.Equal("2 évaluations encore en brouillon", vm.Attention.Donnees[1].Titre);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Quand_tout_est_a_jour_le_panneau_le_dit_au_lieu_d_afficher_zero_evaluation()
    {
        try
        {
            var (vm, _, _) = await CreerAsync();

            Assert.True(vm.Attention.EstVide);
            Assert.Equal("Tout est à jour : aucune absence à justifier ni évaluation en brouillon.", vm.Attention.MessageVide);
            Assert.Equal("0", vm.AbsencesValeur);
            Assert.Equal("Aucune absence en attente de justification", vm.AbsencesDetail);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Une_panne_des_signaux_met_l_attention_en_erreur_avec_un_tiret_sur_la_carte()
    {
        try
        {
            var (vm, _, _) = await CreerAsync(s => s.Pannes.Add("Signaux"));

            Assert.True(vm.Attention.AErreur);
            Assert.Equal("Les points d'attention de Zeinabou Moussa n'ont pas pu être calculés.", vm.Attention.MessageErreur);
            Assert.Equal("—", vm.AbsencesValeur);
        }
        finally { Nettoyer(); }
    }

    // ----- Établissement -----

    [Fact]
    public async Task Une_panne_de_lecture_de_l_etablissement_n_empeche_pas_le_reste_de_l_ecran()
    {
        try
        {
            var (vm, _, _) = await CreerAsync(s =>
            {
                s.Pannes.Add("Etablissement");
                s.Affectations = [Affectation("3ème A", "Mathématiques", AnneeEnCours)];
            });

            Assert.Equal("—", vm.EtablissementEtAnneeAffiche);
            Assert.False(vm.AUneAnnee);
            Assert.True(vm.TableauAffichable);
            Assert.False(vm.EstChargement);
        }
        finally { Nettoyer(); }
    }

    // ----- Navigation -----

    [Fact]
    public async Task Retour_a_la_fiche_et_semaine_complete_posent_leur_contexte_et_demandent_la_navigation()
    {
        try
        {
            var (vm, _, identite) = await CreerAsync();
            var demandes = new List<string>();
            vm.NavigationDemandee += (_, cle) => demandes.Add(cle);

            vm.VoirFicheEnseignantCommand.Execute(null);
            Assert.Equal(identite.Id, ContexteFicheEnseignant.Prochain!.Id);

            vm.VoirSemaineCompleteCommand.Execute(null);
            Assert.Equal((identite.Id, "Zeinabou Moussa"), ContexteEmploiDuTempsEnseignant.Prochain);

            Assert.Equal(["enseignants-fiche", "enseignants-emploi-du-temps"], demandes);
        }
        finally { ContexteEmploiDuTempsEnseignant.Prochain = null; Nettoyer(); }
    }

    [Fact]
    public async Task Fil_d_Ariane_Enseignants_ramene_a_la_liste_et_le_nom_a_la_fiche()
    {
        try
        {
            var (vm, _, _) = await CreerAsync();
            var demandes = new List<string>();
            vm.NavigationDemandee += (_, cle) => demandes.Add(cle);

            Assert.Equal(["Enseignants", "Zeinabou Moussa", "Tableau de bord"], vm.FilAriane.Select(m => m.Texte).ToArray());
            vm.MaillonFilArianeCommand.Execute(vm.FilAriane[0]);
            vm.MaillonFilArianeCommand.Execute(vm.FilAriane[1]);

            Assert.Equal(["enseignants", "enseignants-fiche"], demandes);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Les_actions_de_l_attention_et_les_acces_rapides_ouvrent_presences_et_notes()
    {
        try
        {
            var (vm, _, _) = await CreerAsync();
            var demandes = new List<string>();
            vm.NavigationDemandee += (_, cle) => demandes.Add(cle);

            vm.AllerVersPresencesCommand.Execute(null);
            vm.AllerVersNotesCommand.Execute(null);
            vm.OuvrirActionCommand.Execute("presences");
            vm.OuvrirActionCommand.Execute("notes");
            vm.OuvrirActionCommand.Execute("inconnue");
            vm.OuvrirActionCommand.Execute(null);

            Assert.Equal(["presences", "notes", "presences", "notes"], demandes);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Ouvrir_une_classe_relit_la_classe_complete_et_transmet_son_effectif_reel()
    {
        try
        {
            var classeId = Guid.NewGuid();
            var (vm, _, _) = await CreerAsync(
                s => s.Affectations = [Affectation("3ème A", "Mathématiques", AnneeEnCours, effectif: 32, classeId: classeId)],
                classes: new FausseClasseRepositoryFiche(Classe(classeId, "3ème A")));
            string? demande = null;
            vm.NavigationDemandee += (_, cle) => demande = cle;

            await vm.VoirClasseCommand.ExecuteAsync(classeId);

            Assert.Equal("classes-fiche", demande);
            var carte = ContexteFicheClasse.Prochain;
            Assert.NotNull(carte);
            Assert.Equal(classeId, carte!.Id);
            Assert.Equal("3ème A", carte.Nom);
            Assert.Equal(32, carte.EffectifActuel);
            Assert.Equal(40, carte.Capacite);
            Assert.Null(vm.MessageEchec);
        }
        finally { ContexteFicheClasse.Prochain = null; Nettoyer(); }
    }

    [Fact]
    public async Task Ouvrir_une_classe_inconnue_ne_fait_rien_et_une_panne_ou_une_classe_disparue_ont_leur_message()
    {
        try
        {
            var classeId = Guid.NewGuid();
            var classes = new FausseClasseRepositoryFiche();
            var (vm, _, _) = await CreerAsync(
                s => s.Affectations = [Affectation("3ème A", "Mathématiques", AnneeEnCours, classeId: classeId)], classes: classes);
            var demandes = new List<string>();
            vm.NavigationDemandee += (_, cle) => demandes.Add(cle);

            // Identifiant qui n'est pas dans le panneau : rien.
            await vm.VoirClasseCommand.ExecuteAsync(Guid.NewGuid());
            Assert.Empty(demandes);
            Assert.Null(vm.MessageEchec);

            // Classe du panneau mais absente de la base du poste (supprimée entre-temps).
            await vm.VoirClasseCommand.ExecuteAsync(classeId);
            Assert.Equal("La classe 3ème A est introuvable sur ce poste. Elle a peut-être été supprimée : lancez une synchronisation.", vm.MessageEchec);

            // Lecture des classes en panne : message sans détail technique.
            classes.EnPanne = true;
            await vm.VoirClasseCommand.ExecuteAsync(classeId);
            Assert.Equal("La fiche de la classe 3ème A n'a pas pu s'ouvrir. Réessayez dans un instant.", vm.MessageEchec);
            Assert.DoesNotContain("Panne simulée", vm.MessageEchec);
            Assert.Empty(demandes);

            vm.FermerMessageCommand.Execute(null);
            Assert.False(vm.AUnEchec);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public void Le_constructeur_sans_parametre_se_resout_via_le_conteneur_sans_exception()
    {
        try
        {
            ContexteTableauDeBordEnseignant.Prochain = null;
            var vm = new TableauDeBordEnseignantViewModel();
            Assert.NotNull(vm);
        }
        finally { Nettoyer(); }
    }
}
