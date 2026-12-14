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

/// <summary>Lecture PAR ENSEIGNANT de la Fiche Enseignant et du Tableau de bord sur une VRAIE base SQLite locale (RAPPORT.md §108) : ce qui est lu est celui de l'enseignant consulté, de son
/// établissement et de l'année demandée, jamais celui d'un autre. Chaque test crée son propre établissement : la base locale de test est PARTAGÉE, rien n'est supposé de son contenu.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceFicheEnseignantLocalTests : IDisposable
{
    public ServiceFicheEnseignantLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceFicheEnseignantLocal Service = new();

    private static readonly DateTime Aujourdhui = new(2026, 10, 13);

    private sealed record Monde(
        Guid EtablissementId, Guid EnseignantId, Guid AutreEnseignantId, Guid AnneeCouranteId, Guid AnneePasseeId,
        Guid ClasseA, Guid ClasseB, Guid ClassePassee, Guid Maths, Guid Physique, Guid PeriodeId, Guid TypeEvaluationId);

    /// <summary>Un établissement avec deux enseignants (celui qu'on consulte et un autre dont les données ne doivent JAMAIS apparaître), deux années et trois classes.</summary>
    private static async Task<Monde> CreerMondeAsync(int delaiJustificationJours = 5)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.ApplicationDistanteEnCours = true; // données historiques (années passées) : comme reçues du serveur, hors verrou d'année (§218)
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);
        if (delaiJustificationJours != 5)
        {
            // Le délai est un réglage de l'établissement ; la valeur par défaut (5) suffit à la plupart des tests.
            etablissement.ModifierParametresAcademiques(10m, delaiJustificationJours, 50, false, true, DateTime.UtcNow);
        }

        contexte.Etablissements.Add(etablissement);
        var statut = new StatutEnseignant($"P{Guid.NewGuid():N}"[..10], "Permanent", false, etablissement.Id);
        contexte.StatutsEnseignants.Add(statut);

        var enseignant = new Enseignant(etablissement.Id, "Zeinabou", "Moussa", statut.Id, "ENS-0042", "Féminin", "+227 90 11 22 33", "Licence en mathématiques", "Mathématiques", "zeinabou@ecole.ne");
        var autre = new Enseignant(etablissement.Id, "Ibrahim", "Garba", statut.Id, "ENS-0043");
        contexte.Enseignants.AddRange(enseignant, autre);

        var courante = new AnneeScolaire(etablissement.Id, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15));
        var passee = new AnneeScolaire(etablissement.Id, "2025-2026", new DateTime(2025, 9, 1), new DateTime(2026, 7, 15));
        contexte.AnneesScolaires.AddRange(courante, passee);

        var niveau = new NiveauClasse(etablissement.Id, "3ème", Cycle.College);
        contexte.NiveauxClasses.Add(niveau);
        var classeA = new Classe(etablissement.Id, "3ème A", niveau.Id, courante.Id, Cycle.College, TypeEnseignement.General, salle: "12");
        var classeB = new Classe(etablissement.Id, "4ème B", niveau.Id, courante.Id, Cycle.College, TypeEnseignement.General);
        var classePassee = new Classe(etablissement.Id, "4ème A", niveau.Id, passee.Id, Cycle.College, TypeEnseignement.General);
        contexte.Classes.AddRange(classeA, classeB, classePassee);

        var maths = new Matiere(etablissement.Id, "Mathématiques");
        var physique = new Matiere(etablissement.Id, "Physique");
        contexte.Matieres.AddRange(maths, physique);
        contexte.EnseignantsMatieres.Add(new EnseignantMatiere(etablissement.Id, enseignant.Id, maths.Id));
        contexte.EnseignantsMatieres.Add(new EnseignantMatiere(etablissement.Id, enseignant.Id, physique.Id));
        contexte.EnseignantsMatieres.Add(new EnseignantMatiere(etablissement.Id, autre.Id, maths.Id));

        var periode = new PeriodeNotation(etablissement.Id, courante.Id, "Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 20));
        contexte.PeriodesNotation.Add(periode);
        var type = new TypeEvaluation($"D{Guid.NewGuid():N}"[..8], "Devoir", false, etablissement.Id);
        contexte.TypesEvaluation.Add(type);

        await contexte.SaveChangesAsync(Ct);
        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);

        return new Monde(etablissement.Id, enseignant.Id, autre.Id, courante.Id, passee.Id, classeA.Id, classeB.Id, classePassee.Id, maths.Id, physique.Id, periode.Id, type.Id);
    }

    private static async Task EcrireAsync(Action<GenieSoftLocalDbContext> action)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.ApplicationDistanteEnCours = true; // données historiques (années passées) : comme reçues du serveur, hors verrou d'année (§218)
        action(contexte);
        await contexte.SaveChangesAsync(Ct);
    }

    // ----- Identité -----

    [Fact]
    public async Task L_identite_est_relue_avec_son_statut_ses_matieres_et_un_dossier_d_un_autre_etablissement_est_invisible()
    {
        var monde = await CreerMondeAsync();

        var identite = await Service.ObtenirIdentiteAsync(monde.EnseignantId, Ct);

        Assert.NotNull(identite);
        Assert.Equal(("Zeinabou", "Moussa", "ENS-0042", "Permanent", true), (identite!.Prenom, identite.Nom, identite.CodeEnseignant, identite.StatutLibelle, identite.Actif));
        Assert.Equal("zeinabou@ecole.ne", identite.Email);
        Assert.Equal(2, identite.MatiereIds.Count);

        // Même identifiant lu depuis un AUTRE établissement : introuvable.
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        Assert.Null(await Service.ObtenirIdentiteAsync(monde.EnseignantId, Ct));
        Assert.Null(await Service.ObtenirIdentiteAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task Les_matieres_enseignees_sont_celles_de_cet_enseignant_seulement_par_ordre_alphabetique()
    {
        var monde = await CreerMondeAsync();

        var matieres = await Service.ObtenirMatieresEnseigneesAsync(monde.EnseignantId, Ct);
        var autres = await Service.ObtenirMatieresEnseigneesAsync(monde.AutreEnseignantId, Ct);

        Assert.Equal(["Mathématiques", "Physique"], matieres.Select(m => m.Nom));
        Assert.Equal(["Mathématiques"], autres.Select(m => m.Nom));
    }

    [Fact]
    public async Task Les_annees_sont_triees_de_la_plus_recente_a_la_plus_ancienne()
    {
        var monde = await CreerMondeAsync();

        var annees = await Service.ObtenirAnneesAsync(Ct);

        Assert.Equal(["2026-2027", "2025-2026"], annees.Select(a => a.Libelle));
        Assert.True(annees[0].EstEnCoursLe(Aujourdhui));
        Assert.False(annees[1].EstEnCoursLe(Aujourdhui));
        Assert.Equal(monde.AnneeCouranteId, annees[0].Id);
    }

    // ----- Affectations -----

    private static async Task AffecterAsync(Monde monde)
    {
        await EcrireAsync(c =>
        {
            c.AffectationsEnseignants.Add(new AffectationEnseignant(monde.EtablissementId, monde.EnseignantId, monde.ClasseA, monde.Maths, monde.AnneeCouranteId, 3m, 4m, professeurPrincipal: true));
            c.AffectationsEnseignants.Add(new AffectationEnseignant(monde.EtablissementId, monde.EnseignantId, monde.ClasseA, monde.Physique, monde.AnneeCouranteId, 2m, 2.5m));
            c.AffectationsEnseignants.Add(new AffectationEnseignant(monde.EtablissementId, monde.EnseignantId, monde.ClasseB, monde.Maths, monde.AnneeCouranteId));
            c.AffectationsEnseignants.Add(new AffectationEnseignant(monde.EtablissementId, monde.EnseignantId, monde.ClassePassee, monde.Maths, monde.AnneePasseeId, 3m, 4m));
            // Une affectation d'un AUTRE enseignant dans la même classe : ne doit jamais apparaître.
            c.AffectationsEnseignants.Add(new AffectationEnseignant(monde.EtablissementId, monde.AutreEnseignantId, monde.ClasseA, monde.Maths, monde.AnneeCouranteId));

            var statutEleve = new StatutEleve($"A{Guid.NewGuid():N}"[..10], "Actif", false, monde.EtablissementId, true);
            c.StatutsEleves.Add(statutEleve);
            var eleve1 = new Eleve(monde.EtablissementId, $"M{Guid.NewGuid():N}"[..10], "Awa", "Kader", new DateTime(2012, 4, 9), statutEleve.Id);
            var eleve2 = new Eleve(monde.EtablissementId, $"M{Guid.NewGuid():N}"[..10], "Moussa", "Traoré", new DateTime(2011, 1, 3), statutEleve.Id);
            var eleve3 = new Eleve(monde.EtablissementId, $"M{Guid.NewGuid():N}"[..10], "Fati", "Issa", new DateTime(2011, 6, 3), statutEleve.Id);
            c.Eleves.AddRange(eleve1, eleve2, eleve3);
            c.Inscriptions.Add(new Inscription(monde.EtablissementId, eleve1.Id, monde.AnneeCouranteId, monde.ClasseA, TypeInscription.Nouvelle));
            c.Inscriptions.Add(new Inscription(monde.EtablissementId, eleve2.Id, monde.AnneeCouranteId, monde.ClasseA, TypeInscription.Reinscription));
            // Un élève inscrit dans la MÊME classe mais pour l'ANNÉE passée : ne compte pas dans l'effectif de l'année en cours.
            c.Inscriptions.Add(new Inscription(monde.EtablissementId, eleve3.Id, monde.AnneePasseeId, monde.ClasseA, TypeInscription.Nouvelle));
        });
    }

    [Fact]
    public async Task Les_affectations_de_toutes_les_annees_sont_triees_avec_l_effectif_de_l_annee_de_chacune_et_sans_celles_d_un_autre_enseignant()
    {
        var monde = await CreerMondeAsync();
        await AffecterAsync(monde);

        var toutes = await Service.ObtenirAffectationsAsync(monde.EnseignantId, null, Ct);

        Assert.Equal(4, toutes.Count);
        Assert.Equal(["2026-2027", "2026-2027", "2026-2027", "2025-2026"], toutes.Select(a => a.Annee));
        var maths = toutes.Single(a => a.Classe == "3ème A" && a.Matiere == "Mathématiques");
        Assert.True(maths.ProfesseurPrincipal);
        Assert.Equal(4m, maths.HeuresParSemaine);
        Assert.Equal("12", maths.Salle);
        // 2 élèves inscrits en 2026-2027 dans la 3ème A (le 3ᵉ est inscrit en 2025-2026 : pas compté).
        Assert.Equal(2, maths.Effectif);
        Assert.Equal(0, toutes.Single(a => a.Classe == "4ème B").Effectif);
    }

    [Fact]
    public async Task Une_annee_donnee_ne_retourne_que_ses_affectations_et_une_annee_inconnue_aucune()
    {
        var monde = await CreerMondeAsync();
        await AffecterAsync(monde);

        var courante = await Service.ObtenirAffectationsAsync(monde.EnseignantId, monde.AnneeCouranteId, Ct);
        var passee = await Service.ObtenirAffectationsAsync(monde.EnseignantId, monde.AnneePasseeId, Ct);
        var inconnue = await Service.ObtenirAffectationsAsync(monde.EnseignantId, Guid.Empty, Ct);

        Assert.Equal(3, courante.Count);
        Assert.Single(passee);
        Assert.Equal("4ème A", passee[0].Classe);
        Assert.Empty(inconnue);
    }

    // ----- Créneaux -----

    [Fact]
    public async Task Les_creneaux_sont_ceux_de_cet_enseignant_et_de_l_annee_demandee_tries_par_jour_et_heure()
    {
        var monde = await CreerMondeAsync();
        await EcrireAsync(c =>
        {
            c.CreneauxEdt.Add(new CreneauEdt(monde.EtablissementId, monde.ClasseA, monde.Maths, monde.EnseignantId, monde.AnneeCouranteId, 3, TimeSpan.Parse("08:00"), TimeSpan.Parse("09:00"), "12"));
            c.CreneauxEdt.Add(new CreneauEdt(monde.EtablissementId, monde.ClasseA, monde.Maths, monde.EnseignantId, monde.AnneeCouranteId, 1, TimeSpan.Parse("10:00"), TimeSpan.Parse("11:00")));
            c.CreneauxEdt.Add(new CreneauEdt(monde.EtablissementId, monde.ClassePassee, monde.Maths, monde.EnseignantId, monde.AnneePasseeId, 1, TimeSpan.Parse("08:00"), TimeSpan.Parse("09:00")));
            c.CreneauxEdt.Add(new CreneauEdt(monde.EtablissementId, monde.ClasseB, monde.Maths, monde.AutreEnseignantId, monde.AnneeCouranteId, 1, TimeSpan.Parse("08:00"), TimeSpan.Parse("09:00")));
        });

        var courante = await Service.ObtenirCreneauxAsync(monde.EnseignantId, monde.AnneeCouranteId, Ct);
        var toutes = await Service.ObtenirCreneauxAsync(monde.EnseignantId, null, Ct);

        Assert.Equal([(1, "10:00:00"), (3, "08:00:00")], courante.Select(c => (c.JourSemaine, c.Debut.ToString())));
        Assert.Equal("3ème A", courante[0].Classe);
        Assert.Equal("Mathématiques", courante[0].Matiere);
        Assert.Equal(3, toutes.Count);
        Assert.Empty(await Service.ObtenirCreneauxAsync(monde.EnseignantId, Guid.Empty, Ct));
    }

    // ----- Signaux -----

    [Fact]
    public async Task Les_signaux_comptent_titulariats_creneaux_brouillons_et_absences_de_cet_enseignant_pour_l_annee()
    {
        var monde = await CreerMondeAsync();
        await AffecterAsync(monde);
        await EcrireAsync(c =>
        {
            c.CreneauxEdt.Add(new CreneauEdt(monde.EtablissementId, monde.ClasseA, monde.Maths, monde.EnseignantId, monde.AnneeCouranteId, 3, TimeSpan.Parse("08:00"), TimeSpan.Parse("09:00")));
            c.CreneauxEdt.Add(new CreneauEdt(monde.EtablissementId, monde.ClassePassee, monde.Maths, monde.EnseignantId, monde.AnneePasseeId, 1, TimeSpan.Parse("08:00"), TimeSpan.Parse("09:00")));

            // Évaluations : 2 brouillons dans l'année en cours, 1 soumise (ne compte pas), 1 brouillon d'un autre enseignant, 1 brouillon dans une classe d'une autre année.
            var brouillon1 = new Evaluation(monde.EtablissementId, monde.PeriodeId, monde.ClasseA, monde.Maths, monde.EnseignantId, monde.TypeEvaluationId, "Devoir 1", Aujourdhui);
            var brouillon2 = new Evaluation(monde.EtablissementId, monde.PeriodeId, monde.ClasseB, monde.Maths, monde.EnseignantId, monde.TypeEvaluationId, "Devoir 2", Aujourdhui);
            var soumise = new Evaluation(monde.EtablissementId, monde.PeriodeId, monde.ClasseA, monde.Maths, monde.EnseignantId, monde.TypeEvaluationId, "Devoir 3", Aujourdhui);
            soumise.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
            var autre = new Evaluation(monde.EtablissementId, monde.PeriodeId, monde.ClasseA, monde.Maths, monde.AutreEnseignantId, monde.TypeEvaluationId, "Devoir 4", Aujourdhui);
            var ancienne = new Evaluation(monde.EtablissementId, monde.PeriodeId, monde.ClassePassee, monde.Maths, monde.EnseignantId, monde.TypeEvaluationId, "Devoir 5", Aujourdhui);
            c.Evaluations.AddRange(brouillon1, brouillon2, soumise, autre, ancienne);

            // Présences : 3ème A — absence en attente (comptée), retard sans statut de justification (compté), absence justifiée (non), présent (non), absence trop ancienne (non) ;
            // 4ème B — absence en attente (comptée).
            var eleve = Guid.NewGuid();
            c.Presences.Add(new Presence(monde.EtablissementId, eleve, monde.ClasseA, Aujourdhui.AddDays(-1), StatutPresence.Absent, justificationStatut: StatutJustification.EnAttente));
            c.Presences.Add(new Presence(monde.EtablissementId, eleve, monde.ClasseA, Aujourdhui.AddDays(-2), StatutPresence.Retard));
            c.Presences.Add(new Presence(monde.EtablissementId, eleve, monde.ClasseA, Aujourdhui.AddDays(-1), StatutPresence.Absent, justificationStatut: StatutJustification.Justifiee));
            c.Presences.Add(new Presence(monde.EtablissementId, eleve, monde.ClasseA, Aujourdhui.AddDays(-1), StatutPresence.Present));
            c.Presences.Add(new Presence(monde.EtablissementId, eleve, monde.ClasseA, Aujourdhui.AddDays(-30), StatutPresence.Absent, justificationStatut: StatutJustification.EnAttente));
            c.Presences.Add(new Presence(monde.EtablissementId, eleve, monde.ClasseB, Aujourdhui.AddDays(-3), StatutPresence.Absent, justificationStatut: StatutJustification.EnAttente));
        });

        var signaux = await Service.ObtenirSignauxAsync(monde.EnseignantId, [monde.AnneeCouranteId], Aujourdhui, Ct);

        Assert.Equal(1, signaux.ClassesTitulaire);
        Assert.Equal(1, signaux.Creneaux);
        Assert.Equal(2, signaux.EvaluationsEnBrouillon);
        Assert.Equal(3, signaux.NombreAbsencesEnAttente);
        Assert.Equal([("3ème A", 2), ("4ème B", 1)], signaux.AbsencesEnAttente.Select(a => (a.Classe, a.Nombre)));
    }

    [Fact]
    public async Task Sans_annee_precisee_les_signaux_couvrent_toutes_les_annees_et_une_annee_inconnue_aucune()
    {
        var monde = await CreerMondeAsync();
        await AffecterAsync(monde);
        await EcrireAsync(c =>
        {
            c.CreneauxEdt.Add(new CreneauEdt(monde.EtablissementId, monde.ClasseA, monde.Maths, monde.EnseignantId, monde.AnneeCouranteId, 3, TimeSpan.Parse("08:00"), TimeSpan.Parse("09:00")));
            c.CreneauxEdt.Add(new CreneauEdt(monde.EtablissementId, monde.ClassePassee, monde.Maths, monde.EnseignantId, monde.AnneePasseeId, 1, TimeSpan.Parse("08:00"), TimeSpan.Parse("09:00")));
        });

        Assert.Equal(2, (await Service.ObtenirSignauxAsync(monde.EnseignantId, [], Aujourdhui, Ct)).Creneaux);
        Assert.Equal(0, (await Service.ObtenirSignauxAsync(monde.EnseignantId, [Guid.Empty], Aujourdhui, Ct)).Creneaux);
    }

    [Fact]
    public async Task Le_delai_de_justification_de_l_etablissement_borne_la_fenetre_des_absences()
    {
        var monde = await CreerMondeAsync(delaiJustificationJours: 2);
        await AffecterAsync(monde);
        await EcrireAsync(c =>
        {
            var eleve = Guid.NewGuid();
            c.Presences.Add(new Presence(monde.EtablissementId, eleve, monde.ClasseA, Aujourdhui.AddDays(-1), StatutPresence.Absent, justificationStatut: StatutJustification.EnAttente));
            c.Presences.Add(new Presence(monde.EtablissementId, eleve, monde.ClasseA, Aujourdhui.AddDays(-4), StatutPresence.Absent, justificationStatut: StatutJustification.EnAttente));
        });

        var signaux = await Service.ObtenirSignauxAsync(monde.EnseignantId, [monde.AnneeCouranteId], Aujourdhui, Ct);
        var etablissement = await Service.ObtenirEtablissementAsync(Ct);

        Assert.Equal(1, signaux.NombreAbsencesEnAttente);
        Assert.Equal(("Complexe Scolaire Le Sahel", 2), (etablissement.NomEtablissement, etablissement.DelaiJustificationJours));
    }
}
