using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;
using static GenieSoft.Client.Tests.FicheEnseignantFabrique;

namespace GenieSoft.Client.Tests;

/// <summary>La Fiche Enseignant lit de VRAIES données PAR enseignant, section par section (RAPPORT.md §107 audit, §108 implémentation) : plus de date de naissance, d'adresse, d'historique ni d'alertes
/// inventés, plus d'identité de repli, jamais de « Aucune classe » pour une panne, aucun message technique.</summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsFicheViewModelTests
{
    // ----- Identité -----

    [Fact]
    public async Task L_identite_affichee_vient_de_la_base_et_ne_contient_aucune_valeur_inventee()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync();

            Assert.Equal("Zeinabou Moussa", vm.NomAffiche);
            Assert.Equal("ZM", vm.InitialesAffichees);
            Assert.Equal("ENS-0042", vm.CodeAffiche);
            Assert.Equal("Permanent", vm.ContratAffiche);
            Assert.Equal("Féminin", vm.SexeAffiche);
            Assert.Equal("+227 90 11 22 33", vm.TelephoneAffiche);
            Assert.Equal("zeinabou@ecole.ne", vm.EmailAffiche);
            Assert.Equal("Licence en mathématiques", vm.QualificationAffichee);
            Assert.Equal("Mathématiques", vm.SpecialiteAffichee);
            Assert.Equal("Dossier créé le 5 septembre 2026", vm.DossierCreeLe);
            Assert.Equal("ENS-0042 · Mathématiques", vm.ResumeEntete);
            Assert.True(vm.AUnResumeEntete);
            Assert.Equal("Actif", vm.StatutAffiche);
            Assert.True(vm.FicheAffichable);
            Assert.Equal(["Enseignants", "Zeinabou Moussa"], vm.FilAriane.Select(m => m.Texte));
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Le_numero_de_carte_d_identite_ne_s_affiche_qu_a_qui_peut_modifier_un_enseignant()
    {
        try
        {
            var (gestion, _, _, _, _) = await CreerAsync(s => s.Identite = s.Identite! with { NumeroCarteIdentite = "NE-1234567" },
                permissions: [CodesPermission.EnseignantModifier]);
            Assert.True(gestion.VoitNumeroCarteIdentite);
            Assert.Equal("NE-1234567", gestion.NumeroCarteIdentiteAffiche);
            Nettoyer();

            var (lecture, _, _, _, _) = await CreerAsync(s => s.Identite = s.Identite! with { NumeroCarteIdentite = "NE-1234567" });
            Assert.False(lecture.VoitNumeroCarteIdentite);
        }
        finally { Nettoyer(); }
    }

    [Theory]
    [InlineData(null, "Non renseigné")]
    [InlineData(0, "Moins d'un an")]
    [InlineData(1, "1 an")]
    [InlineData(14, "14 ans")]
    public async Task Les_annees_d_experience_s_affichent_en_toutes_lettres(int? annees, string attendu)
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(s => s.Identite = s.Identite! with { AnneesExperience = annees });

            Assert.Equal(attendu, vm.ExperienceAffichee);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task L_identite_est_relue_en_base_et_remplace_celle_du_contexte()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(s => s.Identite = s.Identite! with { Prenom = "Fatouma", Nom = "Hamidou", Telephone = "+227 96 00 00 00" });

            // Le contexte transmis par la liste portait l'ancienne identité : c'est la base qui fait foi.
            Assert.Equal("Fatouma Hamidou", vm.NomAffiche);
            Assert.Equal("+227 96 00 00 00", vm.TelephoneAffiche);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Sans_enseignant_transmis_la_fiche_n_invente_aucune_identite()
    {
        try
        {
            SessionUtilisateur.Fermer();
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            ContexteFicheEnseignant.Prochain = null;

            var vm = new EnseignantsFicheViewModel(
                new FauxServiceFicheEnseignant(), new FauxEnseignantRepositoryFiche(), new FauxStatutEnseignantRepositoryFiche(),
                new FausseMatiereRepositoryFiche(), new FauxDocumentEnseignantRepositoryFiche(), () => Maintenant);
            await vm.ChargementInitial;

            Assert.Equal("Enseignant", vm.NomAffiche);
            Assert.DoesNotContain("Zeinabou", vm.NomAffiche);
            Assert.False(vm.FicheAffichable);
            Assert.Equal("Aucun enseignant n'est sélectionné. Ouvrez une fiche depuis la liste des enseignants.", vm.ErreurIdentite);
            Assert.False(vm.EstChargement);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Une_session_fermee_donne_un_message_clair()
    {
        try
        {
            var identite = Identite();
            ContexteFicheEnseignant.Prochain = Ligne(identite);
            SessionUtilisateur.Fermer();

            var vm = new EnseignantsFicheViewModel(
                new FauxServiceFicheEnseignant { Identite = identite }, new FauxEnseignantRepositoryFiche(), new FauxStatutEnseignantRepositoryFiche(),
                new FausseMatiereRepositoryFiche(), new FauxDocumentEnseignantRepositoryFiche(), () => Maintenant);
            await vm.ChargementInitial;

            Assert.Equal("Votre session n'est plus ouverte. Reconnectez-vous pour consulter ce dossier.", vm.ErreurIdentite);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Un_dossier_introuvable_dit_de_synchroniser()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(s => s.Identite = null);

            Assert.Equal("Ce dossier est introuvable. Il a peut-être été supprimé, ou il n'est pas encore arrivé sur ce poste : lancez une synchronisation.", vm.ErreurIdentite);
            Assert.False(vm.FicheAffichable);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Une_lecture_d_identite_en_echec_ne_montre_aucun_detail_technique()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(s => s.Pannes.Add("Identite"));

            Assert.Equal("Le dossier de Zeinabou Moussa n'a pas pu être lu. Réessayez dans un instant ; vos données restent en sécurité sur ce poste.", vm.ErreurIdentite);
            Assert.DoesNotContain("Panne simulée", vm.ErreurIdentite);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Un_champ_facultatif_vide_dit_Non_renseigne_et_n_offre_pas_de_copie()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(s => s.Identite = s.Identite! with { Telephone = null, Email = "  ", Qualification = null, Specialite = null, CodeEnseignant = null });

            Assert.Equal("Non renseigné", vm.TelephoneAffiche);
            Assert.Equal("Non renseigné", vm.EmailAffiche);
            Assert.Equal("Non renseigné", vm.QualificationAffichee);
            Assert.Equal("Non renseigné", vm.CodeAffiche);
            Assert.False(vm.TelephoneRenseigne);
            Assert.False(vm.EmailRenseigne);
            Assert.False(vm.CodeRenseigne);
            Assert.False(vm.AUnResumeEntete);
        }
        finally { Nettoyer(); }
    }

    // ----- Sections -----

    [Fact]
    public async Task Les_matieres_enseignees_sont_listees_et_leur_absence_a_son_message()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(s => s.Matieres = [new MatiereEnseignee(Guid.NewGuid(), "Mathématiques"), new MatiereEnseignee(Guid.NewGuid(), "Physique")]);
            Assert.True(vm.Matieres.ADonnees);
            Assert.Equal(["Mathématiques", "Physique"], vm.Matieres.Donnees);

            var (vide, _, _, _, _) = await CreerAsync();
            Assert.True(vide.Matieres.EstVide);
            Assert.Equal("Aucune matière enseignée n'est déclarée pour cet enseignant. Utilisez « Modifier » pour en ajouter.", vide.Matieres.MessageVide);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Les_classes_de_l_annee_en_cours_et_l_historique_viennent_des_affectations_de_cet_enseignant()
    {
        try
        {
            var (vm, service, _, _, _) = await CreerAsync(s => s.Affectations =
            [
                Affectation("3ème A", "Mathématiques", AnneeEnCours, titulaire: true, heures: 4m, effectif: 32),
                Affectation("4ème A", "Mathématiques", AnneePrecedente),
            ]);

            Assert.True(vm.Classes.ADonnees);
            var classes = vm.Classes.Donnees!;
            Assert.Equal("2026-2027", classes.AnneeLibelle);
            var ligne = Assert.Single(classes.Lignes);
            Assert.Equal("3ème A", ligne.Classe);
            Assert.True(ligne.EstTitulaire);
            Assert.Equal("Salle 12 · 32 élèves · 4 h/semaine", ligne.Detail);
            Assert.Equal(2, classes.Historique.Count);
            Assert.Equal("4 h par semaine", classes.Charge);
            // Les affectations de TOUTES les années sont demandées (null) : l'année en cours est triée côté présentation.
            Assert.Null(service.DerniereAnneeAffectations);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Une_panne_de_lecture_des_classes_n_efface_aucune_autre_section_et_ne_dit_pas_Aucune_classe()
    {
        try
        {
            var (vm, service, _, _, _) = await CreerAsync(s =>
            {
                s.Matieres = [new MatiereEnseignee(Guid.NewGuid(), "Mathématiques")];
                s.Pannes.Add("Affectations");
            });

            Assert.True(vm.Classes.AErreur);
            Assert.Equal("Les classes de Zeinabou Moussa n'ont pas pu être chargées.", vm.Classes.MessageErreur);
            Assert.DoesNotContain("Panne simulée", vm.Classes.MessageErreur);
            Assert.False(vm.Classes.EstVide);
            Assert.True(vm.Matieres.ADonnees);
            Assert.True(vm.Planning.ADonnees);
            Assert.False(vm.Alertes.AErreur);

            // « Réessayer » relit la section et efface l'erreur.
            service.Pannes.Clear();
            await vm.Classes.ReessayerCommand.ExecuteAsync(null);
            Assert.False(vm.Classes.AErreur);
            Assert.Null(vm.Classes.MessageErreur);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task L_emploi_du_temps_du_jour_vient_des_creneaux_de_l_annee_en_cours()
    {
        try
        {
            var (vm, service, _, _, _) = await CreerAsync(s => s.Creneaux =
            [
                Creneau("3ème A", "Mathématiques", 2, "10:00", "11:00"),
                Creneau("4ème B", "Mathématiques", 2, "14:00", "15:00"),
            ]);

            Assert.Equal(AnneeEnCours.Id, service.DerniereAnneeCreneaux);
            var planning = vm.Planning.Donnees!;
            Assert.Equal("Aujourd'hui · mardi", planning.Jour);
            Assert.True(planning.Cours[0].EstEnCours);
            Assert.True(planning.Cours[1].EstProchain);
            Assert.Equal("2 cours aujourd'hui · prochain à 14h00", planning.Resume);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Sans_annee_en_cours_aucun_creneau_n_est_demande_pour_toutes_les_annees()
    {
        try
        {
            var (vm, service, _, _, _) = await CreerAsync(s => s.Annees = [AnneePrecedente]);

            // Guid.Empty ne désigne aucune année : jamais « toutes les années » (null).
            Assert.Equal(Guid.Empty, service.DerniereAnneeCreneaux);
            Assert.False(vm.Planning.Donnees!.ADesCours);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Les_alertes_sont_calculees_a_partir_des_donnees_lues_jamais_toujours_vides()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(s => s.Signaux = new SignauxEnseignant(0, 0, 2, [new AbsenceClasse(Guid.NewGuid(), "3ème A", 2)]));

            Assert.True(vm.Alertes.ADonnees);
            var titres = vm.Alertes.Donnees!.Select(a => a.Titre).ToList();
            Assert.Contains("2 absences ou retards en attente de justification", titres);
            Assert.Contains("2 évaluations en brouillon", titres);
            Assert.Contains("Aucune classe pour 2026-2027", titres);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Un_dossier_en_ordre_dit_qu_il_n_y_a_aucune_alerte_apres_calcul()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(
                s => s.Affectations = [Affectation("3ème A", "Mathématiques", AnneeEnCours)],
                preparerDocuments: d =>
                {
                    d.Documents.Add(new DocumentEnseignantApiDto(Guid.NewGuid(), "diplome", "d.pdf", "application/pdf", 10, DateTime.UtcNow));
                    d.Documents.Add(new DocumentEnseignantApiDto(Guid.NewGuid(), "contrat_travail", "c.pdf", "application/pdf", 10, DateTime.UtcNow));
                });

            Assert.True(vm.Alertes.EstVide);
            Assert.Equal("Aucune alerte : tout est en ordre pour cet enseignant.", vm.Alertes.MessageVide);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Une_panne_des_signaux_met_les_alertes_en_erreur_sans_toucher_aux_classes()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(s =>
            {
                s.Affectations = [Affectation("3ème A", "Mathématiques", AnneeEnCours)];
                s.Pannes.Add("Signaux");
            });

            Assert.True(vm.Alertes.AErreur);
            Assert.Equal("Les alertes de Zeinabou Moussa n'ont pas pu être calculées.", vm.Alertes.MessageErreur);
            Assert.True(vm.Classes.ADonnees);
        }
        finally { Nettoyer(); }
    }

    // ----- Documents (seul service en ligne) -----

    [Fact]
    public async Task Les_documents_dits_manquants_apparaissent_dans_les_alertes_avec_un_lien_vers_l_onglet()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync();

            Assert.Equal("0 sur 2 documents fournis", vm.Documents.Donnees!.Resume);
            var alerte = vm.Alertes.Donnees!.Single(a => a.Titre == "Diplôme non déposé");
            Assert.Equal(OngletsFicheEnseignant.Documents, alerte.OngletCible);

            vm.AllerAOngletCommand.Execute(alerte.OngletCible);
            Assert.Equal(OngletsFicheEnseignant.Documents, vm.OngletIndex);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Serveur_injoignable_la_section_documents_le_dit_au_lieu_de_Aucun_document_et_le_reste_de_la_fiche_fonctionne()
    {
        try
        {
            var (vm, _, _, documents, _) = await CreerAsync(
                s => s.Affectations = [Affectation("3ème A", "Mathématiques", AnneeEnCours)],
                preparerDocuments: d => d.EchecLecture = new System.Net.Http.HttpRequestException("No route to host 10.0.0.5:5001"));

            Assert.True(vm.Documents.AErreur);
            Assert.Equal(
                "Les documents de Zeinabou Moussa sont conservés sur le serveur et ne peuvent pas être lus pour l'instant : vérifiez la connexion de ce poste, puis réessayez.",
                vm.Documents.MessageErreur);
            Assert.DoesNotContain("10.0.0.5", vm.Documents.MessageErreur);
            Assert.True(vm.Classes.ADonnees);
            Assert.False(vm.EstChargement);
            // Documents illisibles : aucune alerte « document non déposé » (on n'affirme pas ce qu'on n'a pas lu).
            Assert.DoesNotContain(vm.Alertes.Donnees ?? [], a => a.Titre.Contains("non déposé"));

            documents.EchecLecture = null;
            await vm.Documents.ReessayerCommand.ExecuteAsync(null);
            Assert.True(vm.Documents.ADonnees);
        }
        finally { Nettoyer(); }
    }

    // ----- Droits : la consultation est ouverte, seules les actions sont gardées -----

    [Fact]
    public async Task Sans_droit_la_fiche_se_consulte_mais_aucune_action_n_est_proposee()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync();

            Assert.True(vm.FicheAffichable);
            Assert.False(vm.PeutModifier);
            Assert.False(vm.PeutChangerStatut);
            Assert.False(vm.PeutDeposerDocument);
            Assert.False(vm.PeutTelechargerDocument);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Avec_les_droits_les_actions_sont_proposees()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(permissions:
            [
                CodesPermission.EnseignantModifier, CodesPermission.EnseignantDesactiver, CodesPermission.DocumentEnseignantCreer, CodesPermission.DocumentEnseignantConsulter,
            ]);

            Assert.True(vm.PeutModifier);
            Assert.True(vm.PeutChangerStatut);
            Assert.True(vm.PeutDeposerDocument);
            Assert.True(vm.PeutTelechargerDocument);
        }
        finally { Nettoyer(); }
    }

    // ----- Navigation -----

    [Fact]
    public async Task Retour_et_fil_d_Ariane_demandent_la_liste_et_le_maillon_courant_ne_navigue_pas()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync();
            var demandes = new List<string>();
            vm.NavigationDemandee += (_, cle) => demandes.Add(cle);

            vm.RetourCommand.Execute(null);
            vm.SurMaillonFilAriane(new BreadcrumbItem("Enseignants", false));
            vm.SurMaillonFilAriane(new BreadcrumbItem("Zeinabou Moussa", true));

            Assert.Equal(["enseignants", "enseignants"], demandes);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Le_tableau_de_bord_recoit_l_identite_relue_en_base_et_demande_la_navigation()
    {
        try
        {
            var (vm, _, _, _, identite) = await CreerAsync(s => s.Identite = s.Identite! with { Nom = "Hamidou" });
            string? demande = null;
            vm.NavigationDemandee += (_, cle) => demande = cle;

            vm.VoirTableauDeBordCommand.Execute(null);

            Assert.Equal("enseignants-tableau-de-bord", demande);
            var contexte = Assert.IsType<EnseignantLigne>(ContexteTableauDeBordEnseignant.Prochain);
            Assert.Equal(identite.Id, contexte.Id);
            Assert.Equal("Zeinabou Hamidou", contexte.Nom);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task L_emploi_du_temps_complet_pose_son_contexte_et_demande_la_navigation()
    {
        try
        {
            var (vm, _, _, _, identite) = await CreerAsync();
            string? demande = null;
            vm.NavigationDemandee += (_, cle) => demande = cle;

            vm.VoirEmploiDuTempsCommand.Execute(null);

            Assert.Equal("enseignants-emploi-du-temps", demande);
            Assert.Equal((identite.Id, "Zeinabou Moussa"), ContexteEmploiDuTempsEnseignant.Prochain);
        }
        finally { ContexteEmploiDuTempsEnseignant.Prochain = null; Nettoyer(); }
    }

    // ----- Copie et messages -----

    [Fact]
    public async Task Copier_demande_la_copie_du_texte_reel_mais_jamais_de_Non_renseigne()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync();
            var copies = new List<string>();
            vm.CopieDemandee += (_, texte) => copies.Add(texte);

            vm.CopierCommand.Execute("+227 90 11 22 33");
            vm.CopierCommand.Execute("Non renseigné");
            vm.CopierCommand.Execute("  ");
            vm.CopierCommand.Execute(null);

            Assert.Equal(["+227 90 11 22 33"], copies);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Le_resultat_de_la_copie_est_annonce_en_succes_ou_en_echec_sans_detail_technique()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync();

            vm.SignalerResultatCopie(true, "ENS-0042");
            Assert.Equal("Copié dans le presse-papiers.", vm.MessageConfirmation);
            Assert.Null(vm.MessageEchec);

            vm.SignalerResultatCopie(false, "ENS-0042");
            Assert.Null(vm.MessageConfirmation);
            Assert.Equal("La copie n'a pas abouti. Sélectionnez le texte à la main : ENS-0042.", vm.MessageEchec);

            vm.FermerMessagesCommand.Execute(null);
            Assert.False(vm.AConfirmation);
            Assert.False(vm.AUnEchec);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public void Le_constructeur_sans_parametre_se_resout_via_le_conteneur_sans_exception()
    {
        try
        {
            ContexteFicheEnseignant.Prochain = null;
            var vm = new EnseignantsFicheViewModel();
            Assert.NotNull(vm);
        }
        finally { Nettoyer(); }
    }
}
