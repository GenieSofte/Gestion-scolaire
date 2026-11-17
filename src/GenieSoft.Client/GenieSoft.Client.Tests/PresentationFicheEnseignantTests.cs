using System;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;
using static GenieSoft.Client.Tests.FicheEnseignantFabrique;

namespace GenieSoft.Client.Tests;

/// <summary>Règles d'affichage et de calcul de la Fiche Enseignant et de son tableau de bord, SANS base ni écran (RAPPORT.md §108).</summary>
public class PresentationFicheEnseignantTests
{
    // ----- Formats -----

    [Theory]
    [InlineData(GenieSoft.Domain.Enums.ModeRemuneration.Mensuel, 150000, "150 000 FCFA par mois")]
    [InlineData(GenieSoft.Domain.Enums.ModeRemuneration.Horaire, 2000, "2 000 FCFA de l'heure")]
    public void La_remuneration_s_affiche_selon_le_mode(GenieSoft.Domain.Enums.ModeRemuneration mode, int montant, string attendu) =>
        Assert.Equal(attendu, PresentationFicheEnseignant.Remuneration(new RemunerationApiDto(Guid.NewGuid(), mode, montant)));

    [Fact]
    public void Sans_salaire_prevu_la_fiche_le_dit() =>
        Assert.Equal("Aucun salaire prévu", PresentationFicheEnseignant.Remuneration(null));

    [Theory]
    [InlineData(null, "Non renseigné")]
    [InlineData("", "Non renseigné")]
    [InlineData("   ", "Non renseigné")]
    [InlineData("  Mathématiques ", "Mathématiques")]
    public void Un_champ_facultatif_vide_dit_Non_renseigne_jamais_une_cellule_blanche(string? texte, string attendu) =>
        Assert.Equal(attendu, PresentationFicheEnseignant.Valeur(texte));

    [Theory]
    [InlineData(0, "Aucun élève")]
    [InlineData(1, "1 élève")]
    [InlineData(2, "2 élèves")]
    [InlineData(32, "32 élèves")]
    public void L_effectif_s_accorde(int n, string attendu) => Assert.Equal(attendu, PresentationFicheEnseignant.EffectifTexte(n));

    [Fact]
    public void Les_initiales_sont_celles_du_prenom_et_du_nom() => Assert.Equal("ZM", PresentationFicheEnseignant.Initiales("zeinabou", "moussa"));

    [Fact]
    public void Le_dossier_dit_depuis_quand_il_existe()
    {
        Assert.Equal("Dossier créé le 5 septembre 2026", PresentationFicheEnseignant.DossierCreeLe(new DateTime(2026, 9, 5)));
        Assert.Equal("Date de création inconnue", PresentationFicheEnseignant.DossierCreeLe(default));
    }

    // ----- Année en cours -----

    [Fact]
    public void L_annee_en_cours_est_celle_qui_contient_la_date_et_la_plus_recente_si_deux_se_chevauchent()
    {
        var chevauchante = new AnneeFiche(Guid.NewGuid(), "Rattrapage", new DateTime(2026, 10, 1), new DateTime(2026, 12, 31));

        Assert.Equal(AnneeEnCours, PresentationFicheEnseignant.AnneeEnCours([AnneePrecedente, AnneeEnCours], Maintenant));
        Assert.Equal(chevauchante, PresentationFicheEnseignant.AnneeEnCours([AnneeEnCours, chevauchante], Maintenant));
        Assert.Null(PresentationFicheEnseignant.AnneeEnCours([AnneePrecedente], Maintenant));
    }

    // ----- Classes et charge horaire -----

    [Fact]
    public void Les_classes_de_l_annee_en_cours_passent_en_premier_titulaire_d_abord_avec_leur_detail()
    {
        var affectations = new[]
        {
            Affectation("4ème B", "Mathématiques", AnneeEnCours, heures: 5m, effectif: 28, salle: "8"),
            Affectation("3ème A", "Mathématiques", AnneeEnCours, titulaire: true, heures: 4.5m, effectif: 1, salle: null),
        };

        var classes = PresentationFicheEnseignant.Classes(affectations, [AnneeEnCours, AnneePrecedente], Maintenant);

        Assert.Equal("2026-2027", classes.AnneeLibelle);
        Assert.True(classes.AUneAnneeEnCours);
        Assert.Equal(["3ème A", "4ème B"], classes.Lignes.Select(l => l.Classe));
        Assert.True(classes.Lignes[0].EstTitulaire);
        Assert.Equal("1 élève · 4,5 h/semaine", classes.Lignes[0].Detail);
        Assert.Equal("Salle 8 · 28 élèves · 5 h/semaine", classes.Lignes[1].Detail);
        Assert.Equal("2 classes · 2 matières", classes.Resume);
        Assert.Equal("9,5 h par semaine", classes.Charge);
    }

    [Fact]
    public void Le_resume_compte_les_classes_et_les_matieres_distinctes()
    {
        var maths = Guid.NewGuid();
        var a1 = Affectation("3ème A", "Mathématiques", AnneeEnCours) with { MatiereId = maths };
        var classeB = Guid.NewGuid();
        var a2 = Affectation("3ème B", "Mathématiques", AnneeEnCours, classeId: classeB) with { MatiereId = maths };
        var a3 = Affectation("3ème B", "Physique", AnneeEnCours, classeId: classeB);

        var classes = PresentationFicheEnseignant.Classes([a1, a2, a3], [AnneeEnCours], Maintenant);

        Assert.Equal("2 classes · 2 matières", classes.Resume);
    }

    [Fact]
    public void Sans_heures_renseignees_la_charge_dit_Non_renseignee_et_sans_classe_le_resume_le_dit()
    {
        var sansHeures = PresentationFicheEnseignant.Classes([Affectation("3ème A", "Physique", AnneeEnCours, heures: null)], [AnneeEnCours], Maintenant);
        Assert.Equal("Non renseignée", sansHeures.Charge);

        var vide = PresentationFicheEnseignant.Classes([], [AnneeEnCours], Maintenant);
        Assert.False(vide.ALignes);
        Assert.Equal("Aucune classe affectée", vide.Resume);
        Assert.Empty(vide.Historique);
    }

    [Fact]
    public void Les_annees_passees_vont_dans_l_historique_pas_dans_les_classes_de_l_annee_en_cours()
    {
        var ancienneClasse = Guid.NewGuid();
        var affectations = new[]
        {
            Affectation("3ème A", "Mathématiques", AnneeEnCours),
            Affectation("4ème A", "Mathématiques", AnneePrecedente, classeId: ancienneClasse),
            Affectation("4ème A", "Physique", AnneePrecedente, classeId: ancienneClasse),
        };

        var classes = PresentationFicheEnseignant.Classes(affectations, [AnneeEnCours, AnneePrecedente], Maintenant);

        Assert.Single(classes.Lignes);
        Assert.Equal(["2026-2027", "2025-2026"], classes.Historique.Select(h => h.Titre));
        Assert.True(classes.Historique[0].EstActuelle);
        Assert.False(classes.Historique[0].EstDerniere);
        Assert.True(classes.Historique[1].EstDerniere);
        Assert.Equal("4ème A (Mathématiques, Physique)", classes.Historique[1].Detail);
    }

    [Fact]
    public void Sans_annee_en_cours_aucune_classe_n_est_presentee_comme_actuelle()
    {
        var classes = PresentationFicheEnseignant.Classes([Affectation("4ème A", "Mathématiques", AnneePrecedente)], [AnneePrecedente], Maintenant);

        Assert.False(classes.AUneAnneeEnCours);
        Assert.Equal("Aucune année en cours", classes.AnneeLibelle);
        Assert.False(classes.ALignes);
        Assert.Single(classes.Historique);
    }

    // ----- Emploi du temps -----

    [Fact]
    public void Le_planning_du_jour_marque_le_cours_en_cours_le_prochain_et_les_termines()
    {
        var creneaux = new[]
        {
            Creneau("3ème A", "Mathématiques", 2, "08:00", "09:00"),
            Creneau("4ème B", "Mathématiques", 2, "10:00", "11:00", salle: null),
            Creneau("3ème C", "Physique", 2, "14:00", "15:00"),
            Creneau("3ème A", "Mathématiques", 4, "08:00", "09:00"),
        };

        var planning = PresentationFicheEnseignant.Planning(creneaux, Maintenant);

        Assert.Equal("Aujourd'hui · mardi", planning.Jour);
        Assert.Equal(3, planning.Cours.Count);
        Assert.True(planning.Cours[0].EstTermine);
        Assert.True(planning.Cours[1].EstEnCours);
        Assert.True(planning.Cours[2].EstProchain);
        Assert.Equal("En cours", planning.Cours[1].EtatLibelle);
        Assert.Equal("08h00 – 09h00", planning.Cours[0].Heure);
        Assert.False(planning.Cours[1].ASalle);
        Assert.Equal("3 cours aujourd'hui · prochain à 14h00", planning.Resume);
        Assert.Equal("4 créneaux par semaine", planning.Semaine);
    }

    [Fact]
    public void Journee_terminee_aucun_cours_et_dimanche_ont_chacun_leur_phrase()
    {
        var termine = PresentationFicheEnseignant.Planning([Creneau("3ème A", "Mathématiques", 2, "08:00", "09:00")], Maintenant);
        Assert.Equal("1 cours aujourd'hui · journée terminée", termine.Resume);

        var autreJour = PresentationFicheEnseignant.Planning([Creneau("3ème A", "Mathématiques", 4, "08:00", "09:00")], Maintenant);
        Assert.Equal("Aucun cours ce mardi.", autreJour.Resume);
        Assert.False(autreJour.ADesCours);

        var sansCreneau = PresentationFicheEnseignant.Planning([], Maintenant);
        Assert.Equal("Aucun cours dans l'emploi du temps.", sansCreneau.Resume);
        Assert.Equal("Aucun créneau cette année.", sansCreneau.Semaine);

        // Dimanche = jour 7.
        var dimanche = new DateTime(2026, 10, 18, 9, 0, 0);
        var planningDimanche = PresentationFicheEnseignant.Planning([Creneau("3ème A", "Mathématiques", 7, "08:00", "10:00")], dimanche);
        Assert.True(planningDimanche.Cours[0].EstEnCours);
    }

    [Fact]
    public void Une_autre_annee_ne_presente_jamais_ses_creneaux_comme_ceux_d_aujourd_hui()
    {
        var planning = PresentationFicheEnseignant.PlanningAutreAnnee("2025-2026", [Creneau("3ème A", "Mathématiques", 2, "08:00", "09:00")]);

        Assert.False(planning.ADesCours);
        Assert.Equal("Année 2025-2026", planning.Jour);
        Assert.Equal("Le détail du jour n'est affiché que pour l'année en cours.", planning.Resume);
        Assert.Equal("1 créneau par semaine", planning.Semaine);
    }

    // ----- Documents -----

    [Fact]
    public void Les_documents_ont_une_carte_par_type_avec_leur_etat()
    {
        var depot = new DocumentEnseignantApiDto(Guid.NewGuid(), "diplome", "diplome-zm.pdf", "application/pdf", 2_621_440, new DateTime(2026, 9, 10, 8, 0, 0, DateTimeKind.Utc));

        var documents = PresentationFicheEnseignant.Documents([depot]);

        Assert.Equal(["Diplôme", "Contrat de travail"], documents.Cartes.Select(c => c.Libelle));
        Assert.True(documents.Cartes[0].Fourni);
        Assert.StartsWith("Fourni le ", documents.Cartes[0].Etat);
        Assert.Equal("2,5 Mo", documents.Cartes[0].Taille);
        Assert.Equal("Remplacer", documents.Cartes[0].ActionLibelle);
        Assert.False(documents.Cartes[1].Fourni);
        Assert.Equal("Manquant", documents.Cartes[1].Etat);
        Assert.Equal("Déposer", documents.Cartes[1].ActionLibelle);
        Assert.Equal("1 sur 2 documents fournis", documents.Resume);
        Assert.Equal(1, documents.Manquants);
    }

    [Fact]
    public void Un_type_de_document_inconnu_depose_ailleurs_n_est_jamais_cache()
    {
        var autre = new DocumentEnseignantApiDto(Guid.NewGuid(), "attestation_travail", "attestation.pdf", "application/pdf", 900, DateTime.UtcNow);

        var documents = PresentationFicheEnseignant.Documents([autre]);

        Assert.Equal(3, documents.Cartes.Count);
        Assert.Equal("Attestation travail", documents.Cartes[2].Libelle);
        Assert.Equal("1 sur 3 documents fournis", documents.Resume);
    }

    // ----- Alertes -----

    private static ClassesAffichage ClassesVides() => PresentationFicheEnseignant.Classes([], [AnneeEnCours], Maintenant);

    private static DocumentsAffichage DocumentsComplets() => PresentationFicheEnseignant.Documents(
    [
        new DocumentEnseignantApiDto(Guid.NewGuid(), "diplome", "d.pdf", "application/pdf", 10, DateTime.UtcNow),
        new DocumentEnseignantApiDto(Guid.NewGuid(), "contrat_travail", "c.pdf", "application/pdf", 10, DateTime.UtcNow),
    ]);

    [Fact]
    public void Un_dossier_complet_et_a_jour_n_a_aucune_alerte()
    {
        var classes = PresentationFicheEnseignant.Classes([Affectation("3ème A", "Mathématiques", AnneeEnCours)], [AnneeEnCours], Maintenant);

        var alertes = PresentationFicheEnseignant.Alertes(Identite(), classes, DocumentsComplets(), new SignauxEnseignant(1, 3, 0, []));

        Assert.Empty(alertes);
    }

    [Fact]
    public void Les_alertes_sont_triees_par_gravite_et_chaque_document_manquant_renvoie_vers_l_onglet_Documents()
    {
        var absences = new SignauxEnseignant(1, 3, 2, [new AbsenceClasse(Guid.NewGuid(), "3ème A", 3), new AbsenceClasse(Guid.NewGuid(), "4ème B", 1)]);

        var alertes = PresentationFicheEnseignant.Alertes(
            Identite(telephone: null), ClassesVides(), PresentationFicheEnseignant.Documents([]), absences);

        Assert.Equal(["danger", "warn", "warn", "warn", "info", "info"], alertes.Select(a => a.Gravite));
        Assert.Equal("4 absences ou retards en attente de justification", alertes[0].Titre);
        Assert.Equal("Classes concernées : 3ème A · 4ème B.", alertes[0].Detail);
        Assert.Equal("Aucune classe pour 2026-2027", alertes[1].Titre);
        var diplome = alertes.Single(a => a.Titre == "Diplôme non déposé");
        Assert.Equal(OngletsFicheEnseignant.Documents, diplome.OngletCible);
        Assert.Contains(alertes, a => a.Titre == "2 évaluations en brouillon");
        Assert.Contains(alertes, a => a.Titre == "Aucun numéro de téléphone");
    }

    [Fact]
    public void Une_lecture_en_echec_ne_produit_aucune_alerte_ni_fausse_reassurance_sur_ce_qu_on_n_a_pas_lu()
    {
        // Documents, signaux et classes illisibles (null) : aucune alerte les concernant.
        var alertes = PresentationFicheEnseignant.Alertes(Identite(), null, null, null);

        Assert.Empty(alertes);
    }

    [Fact]
    public void Un_enseignant_archive_est_signale_et_son_affectation_restante_aussi()
    {
        var alertes = PresentationFicheEnseignant.Alertes(Identite(actif: false), null, null, new SignauxEnseignant(2, 5, 0, []));

        Assert.Equal("Dossier archivé", alertes.First(a => a.Gravite == "info").Titre);
        var restant = alertes.Single(a => a.Titre == "Archivé mais encore affecté");
        Assert.Equal("Encore titulaire de 2 classes et 5 créneaux d'emploi du temps : pensez à les réaffecter.", restant.Detail);
    }

    // ----- Archivage -----

    [Fact]
    public void Les_constats_d_archivage_annoncent_ce_qui_reste_a_reaffecter_avec_l_annee()
    {
        var constats = PresentationFicheEnseignant.ConstatsArchivage(
            new SignauxEnseignant(2, 5, 1, [new AbsenceClasse(Guid.NewGuid(), "3ème A", 3)]), "2026-2027");

        Assert.Equal(
        [
            "Titulaire de 2 classes (2026-2027) : pensez à désigner un autre titulaire.",
            "5 créneaux dans l'emploi du temps (2026-2027) : ils restent à réaffecter.",
            "1 évaluation en brouillon (2026-2027) : elles ne seront pas supprimées.",
            "3 absences ou retards en attente de justification dans ses classes.",
        ], constats);
    }

    [Fact]
    public void Sans_signaux_ou_sans_rien_a_signaler_il_n_y_a_aucun_constat()
    {
        Assert.Empty(PresentationFicheEnseignant.ConstatsArchivage(null, "2026-2027"));
        Assert.Empty(PresentationFicheEnseignant.ConstatsArchivage(new SignauxEnseignant(0, 0, 0, []), "2026-2027"));
    }

    // ----- Tableau de bord -----

    [Fact]
    public void Les_classes_du_tableau_regroupent_les_matieres_d_une_meme_classe_et_ne_comptent_son_effectif_qu_une_fois()
    {
        var classeId = Guid.NewGuid();
        var affectations = new[]
        {
            Affectation("3ème A", "Physique", AnneeEnCours, effectif: 32, classeId: classeId),
            Affectation("3ème A", "Mathématiques", AnneeEnCours, titulaire: true, effectif: 32, classeId: classeId),
            Affectation("4ème B", "Mathématiques", AnneeEnCours, effectif: 1, salle: null),
        };

        var classes = PresentationFicheEnseignant.ClassesTableau(affectations);

        Assert.Equal(2, classes.Count);
        Assert.Equal("3ème A", classes[0].Nom);
        Assert.Equal("Mathématiques, Physique", classes[0].Matieres);
        Assert.True(classes[0].EstTitulaire);
        Assert.Equal("32 élèves", classes[0].EffectifAffiche);
        Assert.Equal(" · Salle 12", classes[0].SalleAffichee);
        Assert.Equal("1 élève", classes[1].EffectifAffiche);
        Assert.Equal(string.Empty, classes[1].SalleAffichee);
        Assert.Equal(33, classes.Sum(c => c.Effectif));
        Assert.Equal("3ème A · 4ème B", PresentationFicheEnseignant.ClassesResume(classes));
        Assert.Equal("32 en 3ème A · 1 en 4ème B", PresentationFicheEnseignant.ElevesSuivisDetail(classes));
    }

    [Fact]
    public void Sans_classe_les_resumes_du_tableau_sont_un_tiret()
    {
        Assert.Equal("—", PresentationFicheEnseignant.ClassesResume([]));
        Assert.Equal("—", PresentationFicheEnseignant.ElevesSuivisDetail([]));
    }

    [Fact]
    public void L_attention_n_affiche_que_ce_qui_existe_jamais_zero_evaluation()
    {
        Assert.Empty(PresentationFicheEnseignant.Attention(new SignauxEnseignant(0, 0, 0, []), 5));
        Assert.Empty(PresentationFicheEnseignant.Attention(null, 5));

        var seulementBrouillons = PresentationFicheEnseignant.Attention(new SignauxEnseignant(0, 0, 3, []), 5);
        var evaluation = Assert.Single(seulementBrouillons);
        Assert.Equal("3 évaluations encore en brouillon", evaluation.Titre);
        Assert.Equal("notes", evaluation.Action);
    }

    [Fact]
    public void L_attention_aux_absences_nomme_les_classes_et_le_delai_de_justification()
    {
        var signaux = new SignauxEnseignant(0, 0, 0, [new AbsenceClasse(Guid.NewGuid(), "3ème A", 3), new AbsenceClasse(Guid.NewGuid(), "4ème B", 1)]);

        var item = Assert.Single(PresentationFicheEnseignant.Attention(signaux, 1));

        Assert.True(item.EstDanger);
        Assert.Equal("4 absences ou retards en attente de justification", item.Titre);
        Assert.Equal("3ème A (3) · 4ème B (1) · délai de justification : 1 jour", item.Detail);
        Assert.Equal("presences", item.Action);
        Assert.Equal("Traiter", item.ActionLibelle);
    }

    [Theory]
    [InlineData("4", "Salle 4")]
    [InlineData("Salle 4", "Salle 4")]
    [InlineData(" salle B2 ", "salle B2")]
    [InlineData(null, "")]
    public void LibelleSalle_ne_double_jamais_le_prefixe(string? salle, string attendu) =>
        Assert.Equal(attendu, PresentationFicheEnseignant.LibelleSalle(salle));
}
