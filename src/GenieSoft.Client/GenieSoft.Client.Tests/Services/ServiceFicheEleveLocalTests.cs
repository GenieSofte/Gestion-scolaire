using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Lecture PAR ÉLÈVE de la Fiche Élève sur une VRAIE base SQLite locale (RAPPORT.md §106) : ce qui est lu est celui de l'élève consulté et de son établissement, jamais celui d'un autre.
/// Chaque test crée son propre établissement : la base locale de test est PARTAGÉE, rien n'est supposé de son contenu.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceFicheEleveLocalTests : IDisposable
{
    public ServiceFicheEleveLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceFicheEleveLocal Service = new();

    private sealed record Monde(Guid EtablissementId, Guid StatutActifId, Guid EleveId, Guid AutreEleveId);

    /// <summary>Un établissement avec deux élèves (celui qu'on consulte et un autre dont les données ne doivent JAMAIS apparaître).</summary>
    private static async Task<Monde> CreerMondeAsync(string? adresse = "Quartier Boukoki, Niamey")
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var actif = new StatutEleve($"A{Guid.NewGuid():N}"[..10], "Actif", false, etablissement.Id, true);
        contexte.StatutsEleves.Add(actif);
        var eleve = new Eleve(etablissement.Id, $"M{Guid.NewGuid():N}"[..10], "Awa", "Kader", new DateTime(2012, 4, 9), actif.Id, "Féminin", "Niamey", "École Bonkaney 2", null, adresse);
        var autre = new Eleve(etablissement.Id, $"M{Guid.NewGuid():N}"[..10], "Moussa", "Traoré", new DateTime(2011, 1, 3), actif.Id);
        contexte.Eleves.AddRange(eleve, autre);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        return new Monde(etablissement.Id, actif.Id, eleve.Id, autre.Id);
    }

    private static async Task<T> EcrireAsync<T>(Func<GenieSoftLocalDbContext, Task<T>> action)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.ApplicationDistanteEnCours = true; // données historiques (années passées) : comme reçues du serveur, hors verrou d'année (§218)
        var resultat = await action(contexte);
        await contexte.SaveChangesAsync(Ct);
        return resultat;
    }

    // ----- Identité -----

    [Fact]
    public async Task L_identite_est_relue_adresse_comprise_et_un_dossier_d_un_autre_etablissement_est_invisible()
    {
        var monde = await CreerMondeAsync();

        var eleve = await Service.ObtenirEleveAsync(monde.EleveId, Ct);

        Assert.NotNull(eleve);
        Assert.Equal("Quartier Boukoki, Niamey", eleve!.Adresse);
        Assert.Equal("Niamey", eleve.LieuNaissance);
        Assert.Equal("École Bonkaney 2", eleve.EtablissementPrecedent);
        Assert.Equal(new DateTime(2012, 4, 9), eleve.DateNaissance!.Value.Date);

        // Même identifiant lu depuis un AUTRE établissement : introuvable.
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        Assert.Null(await Service.ObtenirEleveAsync(monde.EleveId, Ct));
        Assert.Null(await Service.ObtenirEleveAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task Une_adresse_vide_reste_vide()
    {
        var monde = await CreerMondeAsync(adresse: null);

        Assert.Null((await Service.ObtenirEleveAsync(monde.EleveId, Ct))!.Adresse);
    }

    // ----- Scolarité -----

    [Fact]
    public async Task La_scolarite_donne_la_classe_la_plus_recente_et_un_parcours_complet_sans_les_donnees_d_un_autre_eleve()
    {
        var monde = await CreerMondeAsync();
        var aujourdHui = DateTime.UtcNow.Date;
        await EcrireAsync(async c =>
        {
            var ancienne = new AnneeScolaire(monde.EtablissementId, "2024-2025", new DateTime(2024, 9, 1), new DateTime(2025, 7, 15));
            var courante = new AnneeScolaire(monde.EtablissementId, "En cours", aujourdHui.AddMonths(-2), aujourdHui.AddMonths(8));
            c.AnneesScolaires.AddRange(ancienne, courante);
            var niveau = new NiveauClasse(monde.EtablissementId, "3ème", Cycle.College);
            c.NiveauxClasses.Add(niveau);
            var classeAncienne = new Classe(monde.EtablissementId, "4ème A", niveau.Id, ancienne.Id, Cycle.College, TypeEnseignement.General);
            var classeCourante = new Classe(monde.EtablissementId, "3ème B", niveau.Id, courante.Id, Cycle.College, TypeEnseignement.General);
            c.Classes.AddRange(classeAncienne, classeCourante);
            c.Inscriptions.Add(new Inscription(monde.EtablissementId, monde.EleveId, ancienne.Id, classeAncienne.Id, TypeInscription.Nouvelle));
            c.Inscriptions.Add(new Inscription(monde.EtablissementId, monde.EleveId, courante.Id, classeCourante.Id, TypeInscription.Reinscription));
            c.Inscriptions.Add(new Inscription(monde.EtablissementId, monde.AutreEleveId, courante.Id, classeCourante.Id, TypeInscription.Nouvelle));
            c.HistoriquesScolaires.Add(new HistoriqueScolaire(monde.EtablissementId, monde.EleveId, "2023-2024", "École Bonkaney 2", "5ème", 13.6m, 4, "Admis"));
            c.HistoriquesScolaires.Add(new HistoriqueScolaire(monde.EtablissementId, monde.AutreEleveId, "2023-2024", "Autre école", "6ème"));
            return 0;
        });

        var scolarite = await Service.ObtenirScolariteAsync(monde.EleveId, Ct);

        Assert.Equal("3ème B", scolarite.ClasseNom);
        Assert.Equal("En cours", scolarite.AnneeLibelle);
        Assert.Equal(["En cours", "2024-2025", "2023-2024"], scolarite.Parcours.Select(p => p.Annee).ToArray());
        Assert.True(scolarite.Parcours[0].EstEnCours);
        Assert.False(scolarite.Parcours[1].EstEnCours);
        Assert.Equal(TypeInscription.Reinscription, scolarite.Parcours[0].TypeInscription);
        var anterieure = scolarite.Parcours[2];
        Assert.Equal(("École Bonkaney 2", "5ème", 13.6m, 4, "Admis"), (anterieure.Etablissement, anterieure.Classe, anterieure.MoyenneGenerale, anterieure.Rang, anterieure.Decision));
        Assert.DoesNotContain(scolarite.Parcours, p => p.Etablissement == "Autre école");
    }

    [Fact]
    public async Task Sans_inscription_la_scolarite_est_vide_sans_classe_inventee()
    {
        var monde = await CreerMondeAsync();

        var scolarite = await Service.ObtenirScolariteAsync(monde.EleveId, Ct);

        Assert.Null(scolarite.ClasseId);
        Assert.Null(scolarite.ClasseNom);
        Assert.Empty(scolarite.Parcours);
    }

    // ----- Tuteurs -----

    [Fact]
    public async Task Les_tuteurs_sont_ceux_de_l_eleve_le_contact_d_urgence_en_tete()
    {
        var monde = await CreerMondeAsync();
        await EcrireAsync(async c =>
        {
            var mere = new Tuteur(monde.EtablissementId, "Fatima", "Souleymane", "+227 90 12 34 56", "Mère", "+227 96 00 11 22", true);
            var oncle = new Tuteur(monde.EtablissementId, "Ali", "Abdou", "+227 91 00 00 00", "Oncle");
            var autre = new Tuteur(monde.EtablissementId, "Zara", "Moussa", "+227 92 00 00 00");
            c.Tuteurs.AddRange(mere, oncle, autre);
            c.ElevesTuteurs.Add(new EleveTuteur(monde.EtablissementId, monde.EleveId, oncle.Id, false, 2));
            c.ElevesTuteurs.Add(new EleveTuteur(monde.EtablissementId, monde.EleveId, mere.Id, true, 1));
            c.ElevesTuteurs.Add(new EleveTuteur(monde.EtablissementId, monde.AutreEleveId, autre.Id, true, 1));
            return 0;
        });

        var tuteurs = await Service.ObtenirTuteursAsync(monde.EleveId, Ct);

        Assert.Equal(["Fatima", "Ali"], tuteurs.Select(t => t.Prenom).ToArray());
        Assert.True(tuteurs[0].ContactUrgence);
        Assert.True(tuteurs[0].EstPayeur);
        Assert.Equal("+227 96 00 11 22", tuteurs[0].TelephoneSecondaire);
    }

    [Fact]
    public async Task Les_tuteurs_liables_excluent_ceux_deja_lies_et_se_cherchent_sans_casse_ni_accents_ou_par_telephone()
    {
        var monde = await CreerMondeAsync();
        await EcrireAsync(async c =>
        {
            var dejaLie = new Tuteur(monde.EtablissementId, "Fatima", "Souleymane", "+227 90 12 34 56", "Mère");
            var hamidou = new Tuteur(monde.EtablissementId, "Hamidou", "Ibrahim", "+227 91 55 55 55", "Père");
            var zeinabou = new Tuteur(monde.EtablissementId, "Zéinabou", "Adamou", "+227 92 11 22 33", "Tante");
            c.Tuteurs.AddRange(dejaLie, hamidou, zeinabou);
            c.ElevesTuteurs.Add(new EleveTuteur(monde.EtablissementId, monde.EleveId, dejaLie.Id, true));
            return 0;
        });

        var tous = await Service.ObtenirTuteursLiablesAsync(monde.EleveId, null, Ct);
        var parNom = await Service.ObtenirTuteursLiablesAsync(monde.EleveId, "zeinabou", Ct);
        var parTelephone = await Service.ObtenirTuteursLiablesAsync(monde.EleveId, "91 55", Ct);
        var aucun = await Service.ObtenirTuteursLiablesAsync(monde.EleveId, "inconnu", Ct);

        Assert.Equal(["Hamidou", "Zéinabou"], tous.Select(t => t.Prenom).Order().ToArray());
        Assert.DoesNotContain(tous, t => t.Prenom == "Fatima");
        Assert.Equal("Zéinabou", Assert.Single(parNom).Prenom);
        Assert.Equal("Hamidou", Assert.Single(parTelephone).Prenom);
        Assert.Empty(aucun);
    }

    // ----- Documents -----

    [Fact]
    public async Task Les_pieces_sont_une_liste_de_controle_des_types_de_l_etablissement_avec_l_etat_de_cet_eleve_seulement()
    {
        var monde = await CreerMondeAsync();
        var (acte, certificat) = await EcrireAsync(async c =>
        {
            var acteNaissance = new TypeDocument($"Acte {Guid.NewGuid():N}"[..12], true, false, monde.EtablissementId);
            var certificatMedical = new TypeDocument($"Cert {Guid.NewGuid():N}"[..12], true, false, monde.EtablissementId);
            var photo = new TypeDocument($"Photo {Guid.NewGuid():N}"[..12], false, false, monde.EtablissementId);
            c.TypesDocument.AddRange(acteNaissance, certificatMedical, photo);
            c.DocumentsEleve.Add(new DocumentEleve(monde.EtablissementId, monde.EleveId, acteNaissance.Id, true));
            c.DocumentsEleve.Add(new DocumentEleve(monde.EtablissementId, monde.AutreEleveId, certificatMedical.Id, true));
            return (acteNaissance, certificatMedical);
        });

        var pieces = (await Service.ObtenirDocumentsAsync(monde.EleveId, Ct)).Where(p => p.TypeDocumentId == acte.Id || p.TypeDocumentId == certificat.Id || p.Nom.StartsWith("Photo")).ToList();

        Assert.Equal(3, pieces.Count);
        Assert.True(pieces.Single(p => p.TypeDocumentId == acte.Id).Fourni);
        // Le certificat est fourni pour l'AUTRE élève : pour celui-ci il manque.
        Assert.False(pieces.Single(p => p.TypeDocumentId == certificat.Id).Fourni);
        Assert.True(pieces.Single(p => p.TypeDocumentId == certificat.Id).Obligatoire);
        // Les obligatoires viennent avant les facultatifs.
        Assert.False(pieces[^1].Obligatoire);
    }

    [Fact]
    public async Task Marquer_une_piece_fournie_enregistre_qui_et_quand_puis_l_annulation_la_remet_a_fournir_sans_doublon()
    {
        var monde = await CreerMondeAsync();
        var acte = await EcrireAsync(c =>
        {
            var type = new TypeDocument($"Acte {Guid.NewGuid():N}"[..12], true, false, monde.EtablissementId);
            c.TypesDocument.Add(type);
            return Task.FromResult(type);
        });
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Aïcha Moussa", [CodesPermission.DocumentEleveCreer]);

        await Service.DefinirPieceFournieAsync(monde.EleveId, acte.Id, true, Ct);
        await Service.DefinirPieceFournieAsync(monde.EleveId, acte.Id, true, Ct); // double clic : sans effet

        var piece = (await Service.ObtenirDocumentsAsync(monde.EleveId, Ct)).Single(p => p.TypeDocumentId == acte.Id);
        Assert.True(piece.Fourni);
        Assert.Equal("Aïcha Moussa", piece.FourniPar);
        Assert.NotNull(piece.FourniLe);
        Assert.False((await Service.ObtenirDocumentsAsync(monde.AutreEleveId, Ct)).Single(p => p.TypeDocumentId == acte.Id).Fourni);

        await Service.DefinirPieceFournieAsync(monde.EleveId, acte.Id, false, Ct);
        await Service.DefinirPieceFournieAsync(monde.EleveId, acte.Id, true, Ct);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Single(await contexte.DocumentsEleve.Where(d => d.EleveId == monde.EleveId && d.TypeDocumentId == acte.Id).ToListAsync(Ct));
    }

    [Fact]
    public async Task Sans_le_droit_marquer_une_piece_est_refuse()
    {
        var monde = await CreerMondeAsync();
        var acte = await EcrireAsync(c =>
        {
            var type = new TypeDocument($"Acte {Guid.NewGuid():N}"[..12], true, false, monde.EtablissementId);
            c.TypesDocument.Add(type);
            return Task.FromResult(type);
        });
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Comptable", [CodesPermission.DocumentEleveConsulter]);

        await Assert.ThrowsAsync<GenieSoft.Domain.Exceptions.DomainException>(() => Service.DefinirPieceFournieAsync(monde.EleveId, acte.Id, true, Ct));
    }

    [Fact]
    public async Task Le_certificat_de_nationalite_est_propose_a_toutes_les_ecoles_sans_doublon_avec_une_piece_du_meme_nom()
    {
        var monde = await CreerMondeAsync();
        Assert.Contains(await Service.ObtenirDocumentsAsync(monde.EleveId, Ct), p => p.TypeDocumentId == TypeDocument.IdCertificatNationalite && p.Obligatoire);

        var propre = await EcrireAsync(c =>
        {
            var type = new TypeDocument("certificat  de nationalité", false, false, monde.EtablissementId);
            c.TypesDocument.Add(type);
            return Task.FromResult(type);
        });

        var pieces = (await Service.ObtenirDocumentsAsync(monde.EleveId, Ct)).Where(p => p.Nom.Contains("nationalité", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.Equal(propre.Id, Assert.Single(pieces).TypeDocumentId);
    }

    // ----- Finances -----

    [Fact]
    public async Task Les_finances_portent_le_nom_de_chaque_frais_le_solde_et_ne_melangent_pas_les_eleves()
    {
        var monde = await CreerMondeAsync();
        await EcrireAsync(async c =>
        {
            var scolarite = new TypeFrais($"Scolarité {Guid.NewGuid():N}"[..14], null, true, false, null, false, monde.EtablissementId);
            var cantine = new TypeFrais($"Cantine {Guid.NewGuid():N}"[..12], null, false, true, null, false, monde.EtablissementId);
            var annuel = new PeriodeFrais($"AN{Guid.NewGuid():N}"[..8], "Annuel", false, monde.EtablissementId);
            var especes = new ModePaiement($"ES{Guid.NewGuid():N}"[..8], "Espèces", false, monde.EtablissementId);
            c.TypesFrais.AddRange(scolarite, cantine);
            c.PeriodesFrais.Add(annuel);
            c.ModesPaiement.Add(especes);

            var echeanceScolarite = new Echeancier(monde.EtablissementId, monde.EleveId, scolarite.Id, annuel.Id, Guid.Parse("20262027-0000-0000-0000-000000000001"), 150000m, new DateTime(2026, 11, 15), 10000m, "Bourse");
            var echeanceCantine = new Echeancier(monde.EtablissementId, monde.EleveId, cantine.Id, annuel.Id, Guid.Parse("20262027-0000-0000-0000-000000000001"), 20000m, null);
            var echeanceAutre = new Echeancier(monde.EtablissementId, monde.AutreEleveId, scolarite.Id, annuel.Id, Guid.Parse("20262027-0000-0000-0000-000000000001"), 99000m, null);
            c.Echeanciers.AddRange(echeanceScolarite, echeanceCantine, echeanceAutre);
            echeanceScolarite.AppliquerPaiement(50000m, DateTime.UtcNow);
            c.Paiements.Add(new Paiement(monde.EtablissementId, monde.EleveId, echeanceScolarite.Id, 50000m, new DateTime(2026, 9, 20), especes.Id, null, null));
            c.Paiements.Add(new Paiement(monde.EtablissementId, monde.AutreEleveId, echeanceAutre.Id, 1000m, new DateTime(2026, 9, 21), especes.Id, null, null));
            return 0;
        });

        var finances = await Service.ObtenirFinancesAsync(monde.EleveId, Ct);

        Assert.Equal(2, finances.Echeanciers.Count);
        Assert.DoesNotContain(finances.Echeanciers, e => e.MontantTotal == 99000m);
        var scolariteLigne = finances.Echeanciers.Single(e => e.Frais.StartsWith("Scolarité"));
        Assert.Equal(("Annuel", 150000m, 10000m, 50000m, 90000m), (scolariteLigne.Periode, scolariteLigne.MontantTotal, scolariteLigne.Reduction, scolariteLigne.Paye, scolariteLigne.Solde));
        Assert.Equal(new DateTime(2026, 9, 20), scolariteLigne.DatePaiementRecent);
        Assert.Contains(finances.Echeanciers, e => e.Frais.StartsWith("Cantine") && e.Solde == 20000m);
        var paiement = Assert.Single(finances.Paiements);
        Assert.Equal((50000m, "Espèces"), (paiement.Montant, paiement.Mode));
        Assert.StartsWith("Scolarité", paiement.Frais);
    }

    // ----- Périodes, notes, présences -----

    private static async Task<(Guid AnneeId, Guid ClasseId, Guid PeriodeEnCoursId, Guid PeriodePasseeId)> InscrireAvecPeriodesAsync(Monde monde)
    {
        var aujourdHui = DateTime.Today;
        return await EcrireAsync(async c =>
        {
            var annee = new AnneeScolaire(monde.EtablissementId, "En cours", aujourdHui.AddMonths(-3), aujourdHui.AddMonths(7));
            c.AnneesScolaires.Add(annee);
            var niveau = new NiveauClasse(monde.EtablissementId, "3ème", Cycle.College);
            c.NiveauxClasses.Add(niveau);
            var classe = new Classe(monde.EtablissementId, "3ème A", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
            c.Classes.Add(classe);
            c.Inscriptions.Add(new Inscription(monde.EtablissementId, monde.EleveId, annee.Id, classe.Id, TypeInscription.Nouvelle));
            var passee = new PeriodeNotation(monde.EtablissementId, annee.Id, "Trimestre 1", aujourdHui.AddMonths(-3), aujourdHui.AddDays(-30));
            var enCours = new PeriodeNotation(monde.EtablissementId, annee.Id, "Trimestre 2", aujourdHui.AddDays(-29), aujourdHui.AddDays(60));
            c.PeriodesNotation.AddRange(passee, enCours);
            return (annee.Id, classe.Id, enCours.Id, passee.Id);
        });
    }

    [Fact]
    public async Task Les_periodes_sont_celles_de_l_annee_de_l_eleve_et_la_periode_en_cours_se_calcule_d_apres_les_dates()
    {
        var monde = await CreerMondeAsync();
        var (_, _, enCoursId, passeeId) = await InscrireAvecPeriodesAsync(monde);
        // Une période d'une AUTRE année ne doit pas apparaître.
        await EcrireAsync(async c =>
        {
            var autreAnnee = new AnneeScolaire(monde.EtablissementId, "2019-2020", new DateTime(2019, 9, 1), new DateTime(2020, 7, 1));
            c.AnneesScolaires.Add(autreAnnee);
            c.PeriodesNotation.Add(new PeriodeNotation(monde.EtablissementId, autreAnnee.Id, "Trimestre ancien", new DateTime(2019, 9, 1), new DateTime(2019, 12, 20)));
            return 0;
        });

        var periodes = await Service.ObtenirPeriodesAsync(monde.EleveId, Ct);

        Assert.Equal(["Trimestre 1", "Trimestre 2"], periodes.Select(p => p.Nom).ToArray());
        Assert.False(periodes.Single(p => p.Id == passeeId).EnCours);
        Assert.True(periodes.Single(p => p.Id == enCoursId).EnCours); // le drapeau stocké n'a jamais été positionné : c'est le calcul par les dates qui répond
    }

    [Fact]
    public async Task Le_bulletin_de_la_periode_est_lu_avec_sa_synthese_et_masque_les_notes_saisies()
    {
        var monde = await CreerMondeAsync();
        var (_, classeId, enCoursId, _) = await InscrireAvecPeriodesAsync(monde);
        await EcrireAsync(async c =>
        {
            var inscription = await c.Inscriptions.FirstAsync(i => i.EleveId == monde.EleveId, Ct);
            var ancien = new Bulletin(monde.EtablissementId, inscription.Id, enCoursId, monde.EleveId, classeId, 1, StatutBulletin.Genere, null);
            var recent = new Bulletin(monde.EtablissementId, inscription.Id, enCoursId, monde.EleveId, classeId, 2, StatutBulletin.Publie, null);
            c.Bulletins.AddRange(ancien, recent);
            c.LignesBulletin.Add(new LigneBulletin(monde.EtablissementId, ancien.Id, null, "Ancienne version", 1m, null, 5m, 5m, 1));
            c.LignesBulletin.Add(new LigneBulletin(monde.EtablissementId, recent.Id, null, "Mathématiques", 4m, "M. Issa", 14m, 12.5m, 3, "Bon trimestre"));
            c.LignesBulletin.Add(new LigneBulletin(monde.EtablissementId, recent.Id, null, "Français", 4m, null, 13m, 11m, 5));
            c.SynthesesBulletin.Add(new SyntheseBulletin(monde.EtablissementId, recent.Id, 13.5m, 11.75m, 6, 40));
            return 0;
        });

        var notes = await Service.ObtenirNotesAsync(monde.EleveId, enCoursId, Ct);

        Assert.NotNull(notes.Bulletin);
        Assert.Equal(StatutBulletin.Publie, notes.Bulletin!.Statut);
        Assert.Equal(["Français", "Mathématiques"], notes.Bulletin.Lignes.Select(l => l.Matiere).ToArray()); // la version la plus récente seulement
        Assert.Equal((13.5m, 11.75m, 6, 40), (notes.Bulletin.MoyenneGenerale, notes.Bulletin.MoyenneClasse, notes.Bulletin.Rang, notes.Bulletin.Effectif));
        Assert.Empty(notes.NotesSaisies);
    }

    [Fact]
    public async Task Sans_bulletin_les_notes_saisies_de_la_periode_sont_lues_pour_cet_eleve_seulement()
    {
        var monde = await CreerMondeAsync();
        var (_, classeId, enCoursId, passeeId) = await InscrireAvecPeriodesAsync(monde);
        await EcrireAsync(async c =>
        {
            var matiere = new Matiere(monde.EtablissementId, $"Maths {Guid.NewGuid():N}"[..12]);
            c.Matieres.Add(matiere);
            var typeEvaluation = new TypeEvaluation($"DV{Guid.NewGuid():N}"[..8], "Devoir", false, monde.EtablissementId);
            c.TypesEvaluation.Add(typeEvaluation);
            var devoir = new Evaluation(monde.EtablissementId, enCoursId, classeId, matiere.Id, Guid.NewGuid(), typeEvaluation.Id, "Devoir 1", DateTime.Today.AddDays(-5), 20m, 2m);
            var devoirAutrePeriode = new Evaluation(monde.EtablissementId, passeeId, classeId, matiere.Id, Guid.NewGuid(), typeEvaluation.Id, "Ancien devoir", DateTime.Today.AddDays(-50), 20m, 1m);
            c.Evaluations.AddRange(devoir, devoirAutrePeriode);
            c.Notes.Add(new Note(monde.EtablissementId, devoir.Id, monde.EleveId, 14m));
            c.Notes.Add(new Note(monde.EtablissementId, devoir.Id, monde.AutreEleveId, 3m));
            c.Notes.Add(new Note(monde.EtablissementId, devoirAutrePeriode.Id, monde.EleveId, 9m));
            return 0;
        });

        var notes = await Service.ObtenirNotesAsync(monde.EleveId, enCoursId, Ct);

        Assert.Null(notes.Bulletin);
        var note = Assert.Single(notes.NotesSaisies);
        Assert.Equal(("Devoir 1", 14m, 20m, 2m, false), (note.Evaluation, note.Valeur, note.NoteMaximale, note.Coefficient, note.Absent));
    }

    [Fact]
    public async Task Les_presences_sont_comptees_sur_la_periode_avec_motifs_justifications_et_alertes_actives()
    {
        var monde = await CreerMondeAsync();
        var (_, classeId, enCoursId, _) = await InscrireAvecPeriodesAsync(monde);
        var periodes = await Service.ObtenirPeriodesAsync(monde.EleveId, Ct);
        var periodeEnCours = periodes.Single(p => p.Id == enCoursId);
        var debut = periodeEnCours.Debut.Date;
        await EcrireAsync(async c =>
        {
            var maladie = new MotifAbsence($"MA{Guid.NewGuid():N}"[..8], "Maladie", false, monde.EtablissementId);
            c.MotifsAbsence.Add(maladie);
            c.Presences.Add(new Presence(monde.EtablissementId, monde.EleveId, classeId, debut.AddDays(1), StatutPresence.Present));
            c.Presences.Add(new Presence(monde.EtablissementId, monde.EleveId, classeId, debut.AddDays(2), StatutPresence.Present));
            c.Presences.Add(new Presence(monde.EtablissementId, monde.EleveId, classeId, debut.AddDays(3), StatutPresence.Absent, maladie.Id, StatutJustification.EnAttente));
            c.Presences.Add(new Presence(monde.EtablissementId, monde.EleveId, classeId, debut.AddDays(4), StatutPresence.Retard, null, StatutJustification.Justifiee));
            // Hors période (T1) et autre élève : ne comptent pas.
            c.Presences.Add(new Presence(monde.EtablissementId, monde.EleveId, classeId, debut.AddDays(-5), StatutPresence.Absent, null, StatutJustification.NonJustifiee));
            c.Presences.Add(new Presence(monde.EtablissementId, monde.AutreEleveId, classeId, debut.AddDays(1), StatutPresence.Absent, null, StatutJustification.EnAttente));
            c.AlertesAbsence.Add(new AlerteAbsence(monde.EtablissementId, monde.EleveId, TypeAlerte.AbsencesRepetees, 3, "3 absences"));
            var traitee = new AlerteAbsence(monde.EtablissementId, monde.EleveId, TypeAlerte.RetardsRepetes, 5);
            traitee.ChangerStatut(StatutAlerte.Traitee, DateTime.UtcNow);
            c.AlertesAbsence.Add(traitee);
            return 0;
        });

        var presences = await Service.ObtenirPresencesAsync(monde.EleveId, periodeEnCours, Ct);
        var toutes = await Service.ObtenirPresencesAsync(monde.EleveId, null, Ct);

        Assert.Equal((4, 2, 1, 1, 1), (presences.JoursEnregistres, presences.Presents, presences.Absents, presences.Retards, presences.AJustifier));
        Assert.Equal(["Retard", "Absent"], presences.Evenements.Select(e => e.Statut == StatutPresence.Retard ? "Retard" : "Absent").ToArray()); // du plus récent au plus ancien
        Assert.Equal("Maladie", presences.Evenements.Single(e => e.Statut == StatutPresence.Absent).Motif);
        var alerte = Assert.Single(presences.AlertesActives); // l'alerte « traitée » n'est plus active
        Assert.Equal((TypeAlerte.AbsencesRepetees, 3, "3 absences"), (alerte.Type, alerte.SeuilAtteint, alerte.Message));
        Assert.Equal(5, toutes.JoursEnregistres); // sans période : toutes les dates de CET élève
        Assert.Single(toutes.Evenements, e => e.Justification == StatutJustification.NonJustifiee); // l'absence hors période est vue sans filtre
    }

    // ----- Statut du dossier, signaux, résumé -----

    [Fact]
    public async Task Le_statut_du_dossier_donne_le_vrai_statut_et_l_historique_avec_noms_lisibles()
    {
        var monde = await CreerMondeAsync();
        var (transfere, auteurId) = await EcrireAsync(async c =>
        {
            var statutTransfere = new StatutEleve($"T{Guid.NewGuid():N}"[..10], "Transféré", false, monde.EtablissementId, false);
            c.StatutsEleves.Add(statutTransfere);
            var utilisateur = new Utilisateur(monde.EtablissementId, $"u{Guid.NewGuid():N}"[..14], new LocalPasswordHasher().Hacher("Secret-1234567"), "Mariama Issa");
            c.Utilisateurs.Add(utilisateur);
            var actif = await c.StatutsEleves.FirstAsync(s => s.Id == monde.StatutActifId, Ct);
            var eleve = await c.Eleves.FirstAsync(e => e.Id == monde.EleveId, Ct);
            eleve.ChangerStatut(statutTransfere.Id, false, DateTime.UtcNow);
            c.HistoriquesStatutsEleves.Add(new HistoriqueStatutEleve(monde.EtablissementId, monde.EleveId, actif.Code, statutTransfere.Code, DateTime.UtcNow.AddMinutes(-5), utilisateur.Id));
            return (statutTransfere, utilisateur.Id);
        });

        var statut = await Service.ObtenirStatutAsync(monde.EleveId, Ct);

        Assert.Equal("Transféré", statut.Libelle);
        Assert.False(statut.EstActif);
        Assert.Equal(transfere.Id, statut.StatutId);
        var changement = Assert.Single(statut.Historique);
        Assert.Equal(("Actif", "Transféré", "Mariama Issa"), (changement.Ancien, changement.Nouveau, changement.Auteur));
        Assert.NotNull(statut.DepuisUtc);
        Assert.NotEqual(Guid.Empty, auteurId);
    }

    [Fact]
    public async Task Les_signaux_comptent_les_justifications_en_attente_et_l_annee_en_cours_sans_inscription()
    {
        var monde = await CreerMondeAsync();
        var aujourdHui = DateTime.UtcNow.Date;
        await EcrireAsync(async c =>
        {
            c.AnneesScolaires.Add(new AnneeScolaire(monde.EtablissementId, "En cours", aujourdHui.AddMonths(-2), aujourdHui.AddMonths(8)));
            return 0;
        });

        var sansInscription = await Service.ObtenirSignauxAsync(monde.EleveId, Ct);
        Assert.True(sansInscription.InscriptionManquantePourAnneeEnCours);
        Assert.Equal(0, sansInscription.AbsencesAJustifier);

        var (_, classeId, _, _) = await InscrireAvecPeriodesAsync(monde);
        await EcrireAsync(async c =>
        {
            c.Presences.Add(new Presence(monde.EtablissementId, monde.EleveId, classeId, DateTime.Today.AddDays(-2), StatutPresence.Absent, null, StatutJustification.EnAttente));
            return 0;
        });

        var inscrit = await Service.ObtenirSignauxAsync(monde.EleveId, Ct);
        Assert.False(inscrit.InscriptionManquantePourAnneeEnCours);
        Assert.Equal(1, inscrit.AbsencesAJustifier);
    }

    [Fact]
    public async Task Le_resume_avant_archivage_donne_la_classe_et_le_solde_restant_du()
    {
        var monde = await CreerMondeAsync();
        await InscrireAvecPeriodesAsync(monde);
        await EcrireAsync(async c =>
        {
            var type = new TypeFrais($"Scol {Guid.NewGuid():N}"[..12], null, true, false, null, false, monde.EtablissementId);
            var periode = new PeriodeFrais($"AN{Guid.NewGuid():N}"[..8], "Annuel", false, monde.EtablissementId);
            c.TypesFrais.Add(type);
            c.PeriodesFrais.Add(periode);
            var echeancier = new Echeancier(monde.EtablissementId, monde.EleveId, type.Id, periode.Id, Guid.Parse("20262027-0000-0000-0000-000000000001"), 100000m, null);
            c.Echeanciers.Add(echeancier);
            echeancier.AppliquerPaiement(40000m, DateTime.UtcNow);
            return 0;
        });

        var resume = await Service.ObtenirResumeAvantArchivageAsync(monde.EleveId, Ct);

        Assert.Equal(("3ème A", 60000m), (resume.ClasseNom, resume.SoldeRestant));
    }
}
