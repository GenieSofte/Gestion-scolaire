using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Finances;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Règles d'affichage et de calcul de la Fiche Élève (RAPPORT.md §106), testées SANS base ni écran : âge, statut financier partagé avec le tableau Finances, statut de chaque frais, alertes,
/// notes (bulletin ou notes saisies), assiduité (même définition que l'écran Présences), parcours, pièces, mention.</summary>
public class PresentationFicheEleveTests
{
    private static readonly DateTime Aujourdhui = new(2026, 10, 15);

    private static EcheancierFiche Echeancier(string frais, decimal total, decimal paye, DateTime? echeance, decimal reduction = 0m) =>
        new(Guid.NewGuid(), frais, "Annuel", total, reduction, paye, Math.Max(0m, total - reduction - paye), echeance, paye > 0 ? new DateTime(2026, 9, 20) : null, paye > 0 ? Guid.NewGuid() : null);

    private static TuteurFiche FicheTuteur() => new(Guid.NewGuid(), "Fatima", "Souleymane", "Mère", true, true, "+227 90 12 34 56", null, 1);

    // ----- Formats et âge -----

    [Theory]
    [InlineData(0, "0")]
    [InlineData(45000, "45 000")]
    [InlineData(1250000, "1 250 000")]
    public void Les_montants_utilisent_l_espace_comme_separateur_de_milliers(int montant, string attendu) =>
        Assert.Equal(attendu, PresentationFicheEleve.FormaterFcfa(montant));

    [Theory]
    [InlineData("2012-04-09", "2026-10-15", 14)]
    [InlineData("2012-10-15", "2026-10-15", 14)] // jour d'anniversaire
    [InlineData("2012-10-16", "2026-10-15", 13)] // la veille de l'anniversaire
    [InlineData("2026-10-15", "2026-10-15", 0)]
    public void L_age_compte_les_annees_revolues(string naissance, string aujourdHui, int attendu) =>
        Assert.Equal(attendu, PresentationFicheEleve.Age(DateTime.Parse(naissance), DateTime.Parse(aujourdHui)));

    [Fact]
    public void L_age_est_inconnu_pour_une_date_absente_ou_future()
    {
        Assert.Null(PresentationFicheEleve.Age(default, Aujourdhui));
        Assert.Null(PresentationFicheEleve.Age(Aujourdhui.AddDays(1), Aujourdhui));
        Assert.Equal("—", PresentationFicheEleve.DateNaissanceAvecAge(default, Aujourdhui));
        Assert.Equal("09/04/2012 (14 ans)", PresentationFicheEleve.DateNaissanceAvecAge(new DateTime(2012, 4, 9), Aujourdhui));
        Assert.Equal("15/10/2025 (1 an)", PresentationFicheEleve.DateNaissanceAvecAge(new DateTime(2025, 10, 15), Aujourdhui));
    }

    [Fact]
    public void Les_initiales_se_calculent_meme_avec_des_noms_vides()
    {
        Assert.Equal("AK", PresentationFicheEleve.Initiales("awa", "kader"));
        Assert.Equal("??", PresentationFicheEleve.Initiales("", ""));
    }

    // ----- Statut financier partagé -----

    [Theory]
    [InlineData(0, 0, null, StatutPaiementCalcule.AJour)]
    [InlineData(0, 100000, "2026-01-01", StatutPaiementCalcule.AJour)] // rien n'est dû : une vieille échéance n'y change rien
    [InlineData(50000, 0, "2026-11-01", StatutPaiementCalcule.AJour)] // échéance à venir
    [InlineData(50000, 0, null, StatutPaiementCalcule.AJour)] // pas d'échéance définie
    [InlineData(50000, 100000, "2026-10-01", StatutPaiementCalcule.EnRetard)] // échéance dépassée de 14 jours
    [InlineData(50000, 0, "2026-10-01", StatutPaiementCalcule.EnRetard)] // rien payé : en retard tant que 30 jours ne sont pas passés
    [InlineData(50000, 100000, "2026-09-14", StatutPaiementCalcule.Impaye)] // 31 jours : impayé, même avec un paiement partiel
    [InlineData(50000, 0, "2026-09-15", StatutPaiementCalcule.EnRetard)] // 30 jours tout juste : encore en retard
    [InlineData(50000, 0, "2026-10-15", StatutPaiementCalcule.AJour)] // l'échéance du jour n'est pas encore dépassée
    public void Le_statut_financier_suit_la_regle_unique_du_tableau_Finances(int solde, int paye, string? echeance, StatutPaiementCalcule attendu) =>
        Assert.Equal(attendu, StatutFinancierEleve.Calculer(solde, paye, echeance is null ? null : DateTime.Parse(echeance), Aujourdhui));

    [Fact]
    public void Une_ligne_non_soldee_depuis_plus_de_30_jours_est_impayee_en_rouge()
    {
        var finances = new FinancesEleve([Echeancier("Scolarité", 150000m, 50000m, new DateTime(2026, 9, 1))], []);
        var ligne = Assert.Single(PresentationFicheEleve.Finances(finances, Aujourdhui).Lignes);
        Assert.Equal(("Impayé", true, false), (ligne.StatutLibelle, ligne.EstImpaye, ligne.EstEnRetard));
    }

    // ----- Finances -----

    [Fact]
    public void Les_finances_totalisent_nets_de_reduction_et_donnent_le_pourcentage_et_le_statut()
    {
        var finances = new FinancesEleve(
        [
            Echeancier("Scolarité", 150000m, 100000m, new DateTime(2026, 11, 15), reduction: 10000m),
            Echeancier("Cantine", 20000m, 20000m, null),
        ], []);

        var affichage = PresentationFicheEleve.Finances(finances, Aujourdhui);

        Assert.Equal("160 000", affichage.MontantDu);   // (150 000 − 10 000) + 20 000
        Assert.Equal("120 000", affichage.MontantPaye);
        Assert.Equal("40 000", affichage.MontantSolde);
        Assert.Equal(75d, affichage.Pourcentage, 5);
        Assert.Equal("À jour", affichage.StatutLibelle);
        Assert.True(affichage.EstAJour);
        Assert.Equal("120 000 FCFA réglés sur 160 000 FCFA · 1 frais réglé sur 2", affichage.TexteResume);
        Assert.Equal("40 000 FCFA", affichage.ProchaineMontant);
        Assert.Equal(" — 15 novembre 2026", affichage.ProchaineSuffixe);
    }

    [Fact]
    public void Chaque_frais_a_son_nom_son_solde_et_son_statut()
    {
        var finances = new FinancesEleve(
        [
            Echeancier("Cantine", 20000m, 20000m, null),                          // réglé
            Echeancier("Transport", 30000m, 10000m, new DateTime(2026, 12, 1)),   // partiel
            Echeancier("Scolarité", 150000m, 0m, new DateTime(2026, 10, 1)),      // en retard
            Echeancier("Uniforme", 25000m, 0m, new DateTime(2026, 12, 20)),       // à venir
        ], []);

        var lignes = PresentationFicheEleve.Finances(finances, Aujourdhui).Lignes.ToDictionary(l => l.Frais);

        Assert.Equal("Réglé", lignes["Cantine"].StatutLibelle);
        Assert.True(lignes["Cantine"].EstRegle);
        Assert.Equal("Partiel", lignes["Transport"].StatutLibelle);
        Assert.Equal("20 000 FCFA", lignes["Transport"].Solde);
        Assert.Equal("En retard", lignes["Scolarité"].StatutLibelle);
        Assert.StartsWith("1", lignes["Scolarité"].Echeance);
        Assert.EndsWith("octobre 2026", lignes["Scolarité"].Echeance);
        Assert.Equal("À venir", lignes["Uniforme"].StatutLibelle);
        Assert.True(lignes["Uniforme"].EstAVenir);
        Assert.All(lignes.Values, l => Assert.False(string.IsNullOrWhiteSpace(l.Frais)));
    }

    [Fact]
    public void Le_recu_n_est_propose_que_pour_un_frais_qui_a_recu_un_paiement()
    {
        var finances = new FinancesEleve([Echeancier("Cantine", 20000m, 5000m, new DateTime(2026, 12, 1)), Echeancier("Transport", 30000m, 0m, new DateTime(2026, 12, 1))], []);

        var lignes = PresentationFicheEleve.Finances(finances, Aujourdhui).Lignes.ToDictionary(l => l.Frais);

        Assert.True(lignes["Cantine"].AvecRecu);
        Assert.False(lignes["Transport"].AvecRecu);
    }

    [Fact]
    public void Un_recu_annule_ne_propose_pas_de_voir_le_recu()
    {
        var finances = new FinancesEleve([], [new PaiementFiche(Guid.NewGuid(), Aujourdhui, 5000m, "Cantine", "Espèces", Guid.NewGuid(), RecuAnnule: true)]);

        var paiement = PresentationFicheEleve.Finances(finances, Aujourdhui).Paiements.Single();

        Assert.False(paiement.AvecRecu);
        Assert.True(paiement.RecuAnnule);
    }

    [Fact]
    public void Sans_aucun_frais_les_finances_sont_vides_sans_chiffre_invente()
    {
        var affichage = PresentationFicheEleve.Finances(new FinancesEleve([], []), Aujourdhui);

        Assert.Equal("0", affichage.MontantDu);
        Assert.Equal(string.Empty, affichage.TexteResume);
        Assert.False(affichage.AProchaineEcheance);
        Assert.Equal("À jour", affichage.StatutLibelle);
    }

    // ----- Notes -----

    [Fact]
    public void Le_bulletin_donne_moyennes_rang_mention_et_decision()
    {
        var bulletin = new BulletinFiche(
            Guid.NewGuid(), StatutBulletin.Publie,
            [
                new LigneBulletinFiche("Mathématiques", 4m, 14m, 12.5m, 3, "Bon trimestre"),
                new LigneBulletinFiche("Français", 4m, null, null, null, null),
            ],
            13.6m, 11.25m, 6, 40, "Admis en classe supérieure", "Continuez ainsi");

        var affichage = PresentationFicheEleve.Notes(new NotesEleve(bulletin, []));

        Assert.True(affichage.ABulletin);
        Assert.True(affichage.BulletinPublie);
        Assert.Equal("13,6 / 20", affichage.MoyenneGenerale);
        Assert.Equal("11,25 / 20", affichage.MoyenneClasse);
        Assert.Equal("6e / 40", affichage.Rang);
        Assert.Equal("Satisfaisant", affichage.Mention);
        Assert.Equal("Admis en classe supérieure", affichage.Decision);
        var maths = affichage.Lignes[0];
        Assert.Equal(("Mathématiques", "4", "14", "12,5", "3e", "Bon trimestre"), (maths.Matiere, maths.Coefficient, maths.Moyenne, maths.MoyenneClasse, maths.Rang, maths.Appreciation));
        var francais = affichage.Lignes[1];
        Assert.Equal(("—", "—", "—"), (francais.Moyenne, francais.Rang, francais.Appreciation));
    }

    [Theory]
    [InlineData(16, "Félicitations")]
    [InlineData(14, "Encouragements")]
    [InlineData(12, "Satisfaisant")]
    [InlineData(10, "Passable")]
    [InlineData(9.99, "Insuffisant")]
    public void La_mention_est_la_meme_que_celle_du_bulletin(double moyenne, string attendu) =>
        Assert.Equal(attendu, MentionsBulletin.Calculer((decimal)moyenne));

    [Fact]
    public void Sans_bulletin_les_notes_saisies_sont_montrees_avec_leur_note_maximale()
    {
        var saisies = new List<NoteSaisieFiche>
        {
            new("Mathématiques", "Devoir 1", new DateTime(2026, 10, 2), 14m, 20m, 2m, false),
            new("Mathématiques", "Interro", new DateTime(2026, 10, 9), 7.5m, 10m, null, false),
            new("Français", "Dictée", new DateTime(2026, 10, 5), null, 20m, 1m, true),
            new("Anglais", "Oral", new DateTime(2026, 10, 7), null, 20m, 1m, false),
        };

        var affichage = PresentationFicheEleve.Notes(new NotesEleve(null, saisies));

        Assert.False(affichage.ABulletin);
        Assert.True(affichage.APasDeBulletin);
        Assert.Null(affichage.Mention);
        Assert.Equal(["14", "7,5 / 10", "Absent", "—"], affichage.NotesSaisies.Select(n => n.Note).ToArray());
        Assert.Equal("—", affichage.NotesSaisies[1].Coefficient);
        Assert.Equal("02/10/2026", affichage.NotesSaisies[0].Date);
    }

    // ----- Présences -----

    [Fact]
    public void Le_taux_est_celui_de_l_ecran_Presences_un_retard_n_est_pas_une_presence()
    {
        // 40 jours : 36 présents, 2 absents, 2 retards → 36/40 = 90 %
        var affichage = PresentationFicheEleve.Presences(new PresencesEleve(40, 36, 2, 2, 0, [], []));

        Assert.Equal("90 %", affichage.Taux);
        Assert.Equal(90d, affichage.TauxValeur, 5);
        Assert.Equal("36 présences sur 40 jours enregistrés · 2 absences · 2 retards", affichage.Resume);
        Assert.True(affichage.AUnTaux);
    }

    [Fact]
    public void Sans_presence_enregistree_aucun_taux_n_est_invente()
    {
        var affichage = PresentationFicheEleve.Presences(new PresencesEleve(0, 0, 0, 0, 0, [], []));

        Assert.Equal("—", affichage.Taux);
        Assert.False(affichage.AUnTaux);
        Assert.Equal("Aucune présence enregistrée pour cette période.", affichage.Resume);
        Assert.Equal("Aucune donnée", affichage.BadgeLibelle);
        Assert.False(affichage.BadgeSucces || affichage.BadgeAvertissement || affichage.BadgeDanger);
    }

    [Fact]
    public void Le_badge_ne_depend_d_aucun_seuil_invente_seulement_des_alertes_et_des_justifications_en_attente()
    {
        var alerte = new AlerteAbsenceFiche(TypeAlerte.AbsencesRepetees, 3, null);

        var danger = PresentationFicheEleve.Presences(new PresencesEleve(40, 30, 10, 0, 4, [], [alerte]));
        var avertissement = PresentationFicheEleve.Presences(new PresencesEleve(40, 30, 10, 0, 4, [], []));
        var succes = PresentationFicheEleve.Presences(new PresencesEleve(40, 30, 10, 0, 0, [], []));

        Assert.Equal(("Alerte d'absence", true), (danger.BadgeLibelle, danger.BadgeDanger));
        Assert.Equal(("À justifier", true), (avertissement.BadgeLibelle, avertissement.BadgeAvertissement));
        // Même 25 % d'absences : sans alerte ni justification en attente, aucun jugement n'est porté.
        Assert.Equal(("Aucune alerte", true), (succes.BadgeLibelle, succes.BadgeSucces));
        Assert.Contains("4 à justifier", avertissement.Resume);
    }

    [Fact]
    public void Les_absences_en_attente_proposent_de_les_justifier_les_autres_non()
    {
        var evenements = new List<EvenementPresenceFiche>
        {
            new(Guid.NewGuid(), new DateTime(2026, 9, 28), StatutPresence.Absent, "Maladie", StatutJustification.EnAttente),
            new(Guid.NewGuid(), new DateTime(2026, 9, 30), StatutPresence.Retard, null, StatutJustification.Justifiee),
            new(Guid.NewGuid(), new DateTime(2026, 10, 2), StatutPresence.Absent, "", StatutJustification.NonJustifiee),
        };

        var lignes = PresentationFicheEleve.Presences(new PresencesEleve(10, 7, 2, 1, 1, evenements, [])).Evenements;

        Assert.Equal(("Absence", "Maladie", "En attente de justification", true), (lignes[0].TypeLibelle, lignes[0].Motif, lignes[0].JustificationLibelle, lignes[0].PeutEtreJustifie));
        Assert.Equal(("Retard", "Motif non précisé", "Justifiée", false), (lignes[1].TypeLibelle, lignes[1].Motif, lignes[1].JustificationLibelle, lignes[1].PeutEtreJustifie));
        Assert.True(lignes[1].EstRetard);
        Assert.Equal("Non justifiée", lignes[2].JustificationLibelle);
        Assert.False(lignes[2].PeutEtreJustifie);
    }

    // ----- Parcours -----

    [Fact]
    public void Le_parcours_melange_inscriptions_et_scolarites_anterieures_du_plus_recent_au_plus_ancien()
    {
        var lignes = new List<LigneParcours>
        {
            new("2024-2025", "5ème", "École Bonkaney 2", null, false, 13.6m, 4, "Admis", new DateTime(2024, 9, 1)),
            new("2026-2027", "3ème A", null, TypeInscription.Reinscription, true, null, null, null, new DateTime(2026, 9, 1)),
            new("2025-2026", "4ème A", null, TypeInscription.Nouvelle, false, null, null, null, new DateTime(2025, 9, 1)),
        };

        var parcours = PresentationFicheEleve.Parcours(lignes);

        Assert.Equal(["2026-2027 · 3ème A", "2025-2026 · 4ème A", "2024-2025 · 5ème"], parcours.Select(p => p.Titre).ToArray());
        Assert.Equal("Année en cours · Réinscription", parcours[0].Detail);
        Assert.Equal("Première inscription", parcours[1].Detail);
        Assert.Equal("École Bonkaney 2 · moyenne 13,6/20 · rang 4 · Admis", parcours[2].Detail);
        Assert.True(parcours[0].EstActuelle);
        Assert.Equal([false, false, true], parcours.Select(p => p.EstDernier).ToArray());
    }

    // ----- Pièces -----

    [Fact]
    public void Les_pieces_sont_une_liste_de_controle_avec_resume_et_manquantes_obligatoires()
    {
        var documents = new List<DocumentFiche>
        {
            new(Guid.NewGuid(), "Acte de naissance", true, true),
            new(Guid.NewGuid(), "Certificat médical", true, false),
            new(Guid.NewGuid(), "Photo d'identité", false, false),
        };

        var affichage = PresentationFicheEleve.Pieces(documents);

        Assert.Equal("1 sur 3 pièces fournies · 1 obligatoire manquante", affichage.Resume);
        Assert.Equal(1, affichage.Manquantes);
        Assert.Equal(["Fournie", "Manquante", "Facultative"], affichage.Pieces.Select(p => p.Libelle).ToArray());
        Assert.Equal("1 / 3", affichage.Compteur);
        Assert.Equal("1 pièce obligatoire manque au dossier.", affichage.Alerte);
        Assert.True(affichage.Pieces[1].EstManquante);
        Assert.True(affichage.Pieces[2].EstNonFournieFacultative);
    }

    [Fact]
    public void Sans_type_de_document_configure_le_resume_le_dit()
    {
        Assert.Equal("Aucun type de document n'est configuré.", PresentationFicheEleve.Pieces([]).Resume);
        Assert.Equal("2 sur 2 pièces fournies", PresentationFicheEleve.Pieces([new(Guid.NewGuid(), "A", true, true), new(Guid.NewGuid(), "B", false, true)]).Resume);
    }

    // ----- Alertes -----

    [Fact]
    public void Un_paiement_en_retard_donne_une_alerte_avec_le_montant_la_date_et_le_nombre_de_jours()
    {
        var finances = new FinancesEleve([Echeancier("Scolarité", 150000m, 0m, new DateTime(2026, 10, 3))], []);

        var alerte = Assert.Single(PresentationFicheEleve.Alertes(finances, [], [FicheTuteur()], null, true, Aujourdhui));

        Assert.Equal("danger", alerte.Gravite);
        Assert.Equal("Paiement en retard : Scolarité", alerte.Titre);
        Assert.Equal("150 000 FCFA dus depuis le 3 octobre 2026 (12 jours).", alerte.Detail);
        Assert.Equal(OngletsFiche.Finances, alerte.OngletCible);
    }

    [Fact]
    public void Au_dela_de_trois_frais_en_retard_les_alertes_se_resument()
    {
        var finances = new FinancesEleve(Enumerable.Range(1, 5).Select(i => Echeancier($"Frais {i}", 10000m, 0m, new DateTime(2026, 9, i))).ToList(), []);

        var alertes = PresentationFicheEleve.Alertes(finances, [], [FicheTuteur()], null, true, Aujourdhui);

        Assert.Equal(4, alertes.Count);
        Assert.Equal("2 autres frais en retard", alertes[3].Titre);
    }

    [Fact]
    public void Les_pieces_obligatoires_manquantes_sont_nommees()
    {
        var documents = new List<DocumentFiche>
        {
            new(Guid.NewGuid(), "Acte de naissance", true, false),
            new(Guid.NewGuid(), "Certificat médical", true, false),
            new(Guid.NewGuid(), "Photo", false, false),
        };

        var alerte = Assert.Single(PresentationFicheEleve.Alertes(null, documents, [FicheTuteur()], null, true, Aujourdhui));

        Assert.Equal("2 pièces obligatoires manquantes", alerte.Titre);
        Assert.Equal("Acte de naissance, Certificat médical", alerte.Detail);
        Assert.Equal(OngletsFiche.Documents, alerte.OngletCible);
    }

    [Fact]
    public void Les_alertes_d_absence_et_les_justifications_en_attente_renvoient_vers_Presences()
    {
        var signaux = new SignauxEleve(1, [new AlerteAbsenceFiche(TypeAlerte.RetardsRepetes, 5, null), new AlerteAbsenceFiche(TypeAlerte.Decrochage, null, "Absent depuis 3 semaines")], false);

        var alertes = PresentationFicheEleve.Alertes(null, null, [FicheTuteur()], signaux, true, Aujourdhui);

        Assert.Equal(["Retards répétés", "Risque de décrochage", "1 absence ou retard à justifier"], alertes.Select(a => a.Titre).ToArray());
        Assert.Equal("Seuil atteint : 5.", alertes[0].Detail);
        Assert.Equal("Absent depuis 3 semaines", alertes[1].Detail);
        Assert.All(alertes, a => Assert.Equal(OngletsFiche.Presences, a.OngletCible));
    }

    [Fact]
    public void Tuteurs_et_contact_d_urgence_sont_signales_mais_sans_lien_d_onglet()
    {
        var sansTuteur = PresentationFicheEleve.Alertes(null, null, [], null, true, Aujourdhui);
        var sansUrgence = PresentationFicheEleve.Alertes(null, null, [new TuteurFiche(Guid.NewGuid(), "A", "B", null, false, false, "90", null, null)], null, true, Aujourdhui);
        var complet = PresentationFicheEleve.Alertes(null, null, [FicheTuteur()], null, true, Aujourdhui);

        Assert.Equal("Aucun tuteur enregistré", Assert.Single(sansTuteur).Titre);
        Assert.Null(sansTuteur[0].OngletCible);
        Assert.Equal("Aucun contact d'urgence désigné", Assert.Single(sansUrgence).Titre);
        Assert.Empty(complet);
    }

    [Fact]
    public void L_absence_d_inscription_n_alerte_que_pour_un_dossier_actif()
    {
        var signaux = new SignauxEleve(0, [], true);

        Assert.Equal("Aucune inscription pour l'année en cours", Assert.Single(PresentationFicheEleve.Alertes(null, null, null, signaux, true, Aujourdhui)).Titre);
        Assert.Empty(PresentationFicheEleve.Alertes(null, null, null, signaux, false, Aujourdhui));
    }

    [Fact]
    public void Une_section_non_lue_ne_produit_jamais_d_alerte() =>
        Assert.Empty(PresentationFicheEleve.Alertes(null, null, null, null, true, Aujourdhui));

    // ----- Statut du dossier -----

    [Fact]
    public void Le_statut_du_dossier_dit_depuis_quand_et_par_qui()
    {
        var quand = new DateTime(2026, 10, 12, 10, 0, 0, DateTimeKind.Utc);
        var statut = new StatutDossier(Guid.NewGuid(), "Transféré", false, quand, [new ChangementStatutFiche(quand, "Actif", "Transféré", "Mariama Issa")]);

        var affichage = PresentationFicheEleve.Statut(statut);

        Assert.Equal("Transféré", affichage.Libelle);
        Assert.False(affichage.EstActif);
        Assert.StartsWith("Depuis le 12 octobre 2026", affichage.Depuis);
        Assert.Equal("Actif → Transféré · par Mariama Issa", affichage.Historique[0].Texte);
    }

    [Fact]
    public void Sans_changement_enregistre_le_statut_ne_pretend_pas_a_une_date()
    {
        var affichage = PresentationFicheEleve.Statut(new StatutDossier(Guid.NewGuid(), "Actif", true, null, []));

        Assert.Equal("Aucun changement de statut enregistré", affichage.Depuis);
        Assert.False(affichage.AUnHistorique);
    }

    // ----- Finances, Travail 4 -----

    [Fact]
    public void Un_frais_annule_reste_visible_en_bas_barre_et_ne_compte_plus_dans_le_du_et_son_paye_devient_credit()
    {
        var annule = Echeancier("Cantine", 20000m, 15000m, new DateTime(2026, 9, 1));
        var finances = new FinancesEleve(
        [
            annule with { Etat = GenieSoft.Domain.Enums.EtatEcheancier.Annule, MotifEtat = "Ne mange pas à la cantine", EtatChangePar = "Awa Diallo",
                          EtatChangeLe = new DateTime(2026, 10, 2) },
            Echeancier("Scolarité", 150000m, 0m, new DateTime(2026, 11, 15)),
        ], []) { DejaRembourse = 5000m };

        var affichage = PresentationFicheEleve.Finances(finances, Aujourdhui);

        Assert.Equal("150 000", affichage.MontantDu);
        Assert.Equal("15 000", affichage.MontantPaye);
        Assert.Equal(("10 000", true), (affichage.MontantCredit, affichage.ACredit)); // 15 000 payés en trop − 5 000 déjà rendus
        Assert.False(affichage.AAlerte); // l'annulé, même échu, n'est ni en retard ni impayé
        var derniere = affichage.Lignes[^1];
        Assert.True(derniere.EstAnnule);
        Assert.Equal("Annulé le 2 octobre 2026 par Awa Diallo : Ne mange pas à la cantine", derniere.DetailEtat);
    }

    [Fact]
    public void Les_totaux_de_la_fiche_sont_ceux_du_calcul_unique()
    {
        var lignes = new[]
        {
            Echeancier("Scolarité", 150000m, 160000m, null, reduction: 10000m),
            Echeancier("Tenue", 30000m, 0m, new DateTime(2026, 9, 1)),
        };
        var attendu = GenieSoft.Domain.Common.SituationPaiement.Totaux(lignes.Select(l => (l.NetDu, l.Paye)));

        var affichage = PresentationFicheEleve.Finances(new FinancesEleve(lignes, []), Aujourdhui);

        Assert.Equal((PresentationFicheEleve.FormaterFcfa(attendu.TotalDu), PresentationFicheEleve.FormaterFcfa(attendu.TotalPaye),
            PresentationFicheEleve.FormaterFcfa(attendu.Reste)), (affichage.MontantDu, affichage.MontantPaye, affichage.MontantSolde));
        Assert.Equal("1 frais en retard, dont 1 impayé depuis plus de 30 jours.", affichage.Alerte);
    }
}
