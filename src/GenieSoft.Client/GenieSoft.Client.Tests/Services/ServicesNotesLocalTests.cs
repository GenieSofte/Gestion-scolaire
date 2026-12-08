using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Services locaux des notes, des évaluations et de leur historique, sur une VRAIE base SQLite locale (RAPPORT.md §110, lots 1C à 1F). Avant : la voie locale — la voie normale — ne contrôlait ni les droits,
/// ni le barème, ni « évaluation verrouillée = notes figées », ni la cohérence absent/valeur ; elle envoyait toutes les cellules (même vides ou inchangées) et n'écrivait aucun historique. Chaque test crée son
/// propre établissement : la base locale de test est PARTAGÉE, rien n'est supposé de son contenu.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServicesNotesLocalTests : IDisposable
{
    public ServicesNotesLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceNotesLocal Notes = new();
    private static readonly ServiceEvaluationsLocal Evaluations = new();
    private static readonly ServiceHistoriqueNotesLocal Historique = new();

    private static readonly string[] Saisie = [CodesPermission.NoteCreer];
    private static readonly string[] Enseignant = [CodesPermission.NoteCreer, CodesPermission.EvaluationCreer, CodesPermission.EvaluationSoumettre];
    private static readonly string[] Direction = [CodesPermission.NoteCreer, CodesPermission.EvaluationCreer, CodesPermission.EvaluationSoumettre, CodesPermission.EvaluationValider];

    private sealed record Monde(
        Guid EtablissementId, Guid UtilisateurId, Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeId,
        Guid Eleve1, Guid Eleve2, Guid Eleve3, Guid EvaluationId);

    private static async Task<Monde> CreerMondeAsync(string[] permissions, decimal bareme = 20m, StatutEvaluation statut = StatutEvaluation.Brouillon)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);

        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..14], new LocalPasswordHasher().Hacher("Secret-1234567"), "Mariama Issa");
        contexte.Utilisateurs.Add(utilisateur);

        var statutEnseignant = new StatutEnseignant($"P{Guid.NewGuid():N}"[..10], "Permanent", false, etablissement.Id);
        contexte.StatutsEnseignants.Add(statutEnseignant);
        var enseignant = new Enseignant(etablissement.Id, "Halima", "Issoufou", statutEnseignant.Id, "ENS-0001");
        contexte.Enseignants.Add(enseignant);

        var annee = new AnneeScolaire(etablissement.Id, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15));
        contexte.AnneesScolaires.Add(annee);
        var periode = new PeriodeNotation(etablissement.Id, annee.Id, "Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 15));
        contexte.PeriodesNotation.Add(periode);
        var niveau = new NiveauClasse(etablissement.Id, "6ème", Cycle.College);
        contexte.NiveauxClasses.Add(niveau);
        var classe = new Classe(etablissement.Id, "6ème A", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
        contexte.Classes.Add(classe);
        var matiere = new Matiere(etablissement.Id, "Mathématiques");
        contexte.Matieres.Add(matiere);
        contexte.Add(new EnseignantMatiere(etablissement.Id, enseignant.Id, matiere.Id));
        contexte.Add(new AffectationEnseignant(etablissement.Id, enseignant.Id, classe.Id, matiere.Id, annee.Id, null, null, false));
        var type = new TypeEvaluation($"D{Guid.NewGuid():N}"[..8], "Devoir", false, etablissement.Id);
        contexte.TypesEvaluation.Add(type);

        var actif = new StatutEleve($"A{Guid.NewGuid():N}"[..10], "Actif", false, etablissement.Id, true);
        contexte.StatutsEleves.Add(actif);
        var eleves = new[] { "Aminata", "Boubacar", "Zeinabou" }
            .Select((prenom, i) => new Eleve(etablissement.Id, $"M{Guid.NewGuid():N}"[..10], prenom, "Souleymane", new DateTime(2012, 1, 1 + i), actif.Id, "Féminin", "Niamey", null, null, null))
            .ToList();
        contexte.Eleves.AddRange(eleves);

        var evaluation = new Evaluation(etablissement.Id, periode.Id, classe.Id, matiere.Id, enseignant.Id, type.Id, "Devoir 1", new DateTime(2026, 10, 14), bareme, 1m);
        if (statut != StatutEvaluation.Brouillon)
        {
            evaluation.Soumettre(utilisateur.Id, DateTime.UtcNow);
        }

        if (statut == StatutEvaluation.Validee)
        {
            evaluation.Valider(utilisateur.Id, DateTime.UtcNow);
        }

        contexte.Evaluations.Add(evaluation);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Mariama Issa", permissions);
        return new Monde(etablissement.Id, utilisateur.Id, periode.Id, classe.Id, matiere.Id, enseignant.Id, type.Id, eleves[0].Id, eleves[1].Id, eleves[2].Id, evaluation.Id);
    }

    private static async Task<List<Note>> LireNotesAsync(Guid evaluationId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.Notes.AsNoTracking().Where(n => n.EvaluationId == evaluationId).ToListAsync(Ct);
    }

    private static async Task<List<JournalAuditNotes>> LireJournalNotesAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournalAuditNotes.AsNoTracking().Where(j => j.EtablissementId == etablissementId).OrderBy(j => j.DateCreation).ToListAsync(Ct);
    }

    private static async Task<List<JournalAudit>> LireAuditAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournauxAudit.AsNoTracking().Where(a => a.EtablissementId == etablissementId).OrderBy(a => a.Horodatage).ToListAsync(Ct);
    }

    private static NoteLotItemApiRequest Item(Monde monde, Guid eleve, decimal? valeur, bool absent = false) => new(monde.EvaluationId, eleve, valeur, absent);

    /// <summary>Sérialise comme JournalAuditDecisions.Ajouter (correctif du 2026-10-17) : les
    /// valeurs attendues d'une trace d'audit s'écrivent comme le dictionnaire que le service produit,
    /// jamais comme une chaîne JSON écrite à la main (fragile face à l'échappement Unicode par défaut).</summary>
    private static string Json(IReadOnlyDictionary<string, object?> valeurs) => System.Text.Json.JsonSerializer.Serialize(valeurs);

    // ----- Saisie : droit -----

    [Fact]
    public async Task Sans_le_droit_de_saisie_le_lot_est_refuse_avec_un_message_clair_et_rien_n_est_ecrit()
    {
        var monde = await CreerMondeAsync([]);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 12m)], Ct));

        Assert.Equal("Vous n'avez pas le droit de saisir des notes. Demandez à un administrateur de le faire.", ex.Message);
        Assert.Empty(await LireNotesAsync(monde.EvaluationId));
        Assert.Empty(await LireJournalNotesAsync(monde.EtablissementId));
    }

    // ----- Saisie : création, cellules vides, historique -----

    [Fact]
    public async Task La_premiere_saisie_cree_les_notes_et_ecrit_l_historique_mais_une_cellule_vide_ne_cree_aucune_ligne()
    {
        var monde = await CreerMondeAsync(Saisie);

        await Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 14.5m), Item(monde, monde.Eleve2, null, absent: true), Item(monde, monde.Eleve3, null)], Ct);

        var notes = await LireNotesAsync(monde.EvaluationId);
        Assert.Equal(2, notes.Count);
        Assert.Equal(14.5m, notes.Single(n => n.EleveId == monde.Eleve1).Valeur);
        Assert.True(notes.Single(n => n.EleveId == monde.Eleve2).Absent);
        Assert.DoesNotContain(notes, n => n.EleveId == monde.Eleve3);

        var journal = await LireJournalNotesAsync(monde.EtablissementId);
        Assert.Equal(2, journal.Count);
        Assert.Contains(journal, j => j.Action == ActionsJournalNotes.Creation && j.NouvelleValeur == 14.5m && j.EffectuePar == monde.UtilisateurId);
        Assert.Contains(journal, j => j.Action == ActionsJournalNotes.Absence);
    }

    [Fact]
    public async Task Une_valeur_inchangee_n_est_ni_redatee_ni_consignee_et_une_valeur_modifiee_l_est()
    {
        var monde = await CreerMondeAsync(Saisie);
        await Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 12m), Item(monde, monde.Eleve2, 9m)], Ct);
        var avant = (await LireNotesAsync(monde.EvaluationId)).Single(n => n.EleveId == monde.Eleve1);

        await Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 12m), Item(monde, monde.Eleve2, 11m)], Ct);

        var apres = await LireNotesAsync(monde.EvaluationId);
        Assert.Equal(avant.DateModification, apres.Single(n => n.EleveId == monde.Eleve1).DateModification);
        Assert.Equal(11m, apres.Single(n => n.EleveId == monde.Eleve2).Valeur);

        var journal = await LireJournalNotesAsync(monde.EtablissementId);
        Assert.Equal(3, journal.Count); // 2 créations + 1 modification : rien pour la valeur inchangée
        var modification = Assert.Single(journal, j => j.Action == ActionsJournalNotes.Modification);
        Assert.Equal(9m, modification.AncienneValeur);
        Assert.Equal(11m, modification.NouvelleValeur);
    }

    [Fact]
    public async Task Retirer_une_note_la_remet_a_non_note_et_consigne_le_retrait_avec_l_ancienne_valeur()
    {
        var monde = await CreerMondeAsync(Saisie);
        await Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 13m)], Ct);

        await Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, null)], Ct);

        var note = Assert.Single(await LireNotesAsync(monde.EvaluationId));
        Assert.Null(note.Valeur);
        Assert.False(note.Absent);
        var retrait = Assert.Single((await LireJournalNotesAsync(monde.EtablissementId)).Where(j => j.Action == ActionsJournalNotes.Retrait));
        Assert.Equal(13m, retrait.AncienneValeur);
        Assert.Null(retrait.NouvelleValeur);
    }

    // ----- Saisie : règles du Domaine -----

    [Fact]
    public async Task Une_note_au_dessus_du_bareme_est_refusee_et_tout_le_lot_est_annule()
    {
        var monde = await CreerMondeAsync(Saisie, bareme: 20m);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 12m), Item(monde, monde.Eleve2, 150m)], Ct));

        Assert.Equal("La note doit être comprise entre 0 et 20.", ex.Message);
        Assert.Empty(await LireNotesAsync(monde.EvaluationId)); // tout ou rien : la note valide n'est pas écrite non plus
        Assert.Empty(await LireJournalNotesAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Le_bareme_de_l_evaluation_borne_la_note()
    {
        var monde = await CreerMondeAsync(Saisie, bareme: 10m);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 10.5m)], Ct));

        Assert.Equal("La note doit être comprise entre 0 et 10.", ex.Message);
    }

    [Fact]
    public async Task Un_eleve_absent_avec_une_valeur_est_refuse()
    {
        var monde = await CreerMondeAsync(Saisie);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 15m, absent: true)], Ct));

        Assert.Equal("Un élève absent ne peut pas avoir de note : choisissez « Noté » ou « Absent », pas les deux.", ex.Message);
        Assert.Empty(await LireNotesAsync(monde.EvaluationId));
    }

    [Fact]
    public async Task Une_evaluation_verrouillee_refuse_la_saisie_sur_le_poste_aussi_pas_seulement_a_l_ecran()
    {
        var monde = await CreerMondeAsync(Saisie, statut: StatutEvaluation.Validee);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 12m)], Ct));

        Assert.Equal("L'évaluation « Devoir 1 » est verrouillée : ses notes ne peuvent plus être modifiées.", ex.Message);
        Assert.Empty(await LireNotesAsync(monde.EvaluationId));
    }

    [Fact]
    public async Task Une_evaluation_ou_un_eleve_inconnu_est_refuse_et_celui_d_un_autre_etablissement_est_invisible()
    {
        var autre = await CreerMondeAsync(Saisie);
        var monde = await CreerMondeAsync(Saisie);

        var evaluationInconnue = await Assert.ThrowsAsync<DomainException>(() =>
            Notes.EnregistrerNotesLotAsync([new NoteLotItemApiRequest(Guid.NewGuid(), monde.Eleve1, 10m, false)], Ct));
        var eleveInconnu = await Assert.ThrowsAsync<DomainException>(() => Notes.EnregistrerNotesLotAsync([Item(monde, Guid.NewGuid(), 10m)], Ct));
        var autreEtablissement = await Assert.ThrowsAsync<DomainException>(() =>
            Notes.EnregistrerNotesLotAsync([new NoteLotItemApiRequest(autre.EvaluationId, monde.Eleve1, 10m, false)], Ct));

        Assert.Equal("Évaluation introuvable.", evaluationInconnue.Message);
        Assert.Equal("Élève introuvable.", eleveInconnu.Message);
        Assert.Equal("Évaluation introuvable.", autreEtablissement.Message);
        Assert.Empty(await LireNotesAsync(autre.EvaluationId));
    }

    // ----- Évaluations : droits, règles, audit -----

    private static CreerEvaluationApiRequest NouvelleEvaluation(Monde monde, string nom = "Devoir 2", DateTime? date = null, decimal? bareme = 20m, decimal? coefficient = 1m) =>
        new(monde.PeriodeId, monde.ClasseId, monde.MatiereId, monde.EnseignantId, monde.TypeId, nom, date ?? new DateTime(2026, 10, 20), bareme, coefficient);

    [Fact]
    public async Task Creer_une_evaluation_sans_le_droit_est_refuse()
    {
        var monde = await CreerMondeAsync(Saisie);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Evaluations.CreerEvaluationAsync(NouvelleEvaluation(monde), Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une évaluation. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task Creer_une_evaluation_ecrit_une_trace_lisible_dans_le_journal_d_audit()
    {
        var monde = await CreerMondeAsync(Enseignant);

        var id = await Evaluations.CreerEvaluationAsync(NouvelleEvaluation(monde, "  Devoir   2 "), Ct);

        var liste = await Evaluations.ObtenirEvaluationsAsync(Ct);
        Assert.Contains(liste, e => e.Id == id && e.Nom == "Devoir 2");
        var trace = Assert.Single(await LireAuditAsync(monde.EtablissementId));
        Assert.Equal(ActionsAudit.Creation, trace.Action);
        Assert.Equal(ModulesAudit.Notes, trace.Module);
        Assert.Equal(nameof(Evaluation), trace.TypeEntite);
        Assert.Equal(
            Json(new Dictionary<string, object?> { ["Evaluation"] = "Devoir 2", ["Bareme"] = "20", ["Coefficient"] = "1" }),
            trace.NouvellesValeurs);
    }

    [Fact]
    public async Task Une_date_hors_de_la_periode_est_refusee_avec_les_bornes_et_rien_n_est_cree()
    {
        var monde = await CreerMondeAsync(Enseignant);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Evaluations.CreerEvaluationAsync(NouvelleEvaluation(monde, date: new DateTime(2027, 2, 1)), Ct));

        Assert.Equal("La date doit être comprise entre le 01/09/2026 et le 15/12/2026.", ex.Message);
        Assert.Single((await Evaluations.ObtenirEvaluationsAsync(Ct)).Where(e => e.PeriodeId == monde.PeriodeId)); // seule celle de départ
        Assert.Empty(await LireAuditAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Un_bareme_ou_un_coefficient_hors_bornes_est_refuse()
    {
        var monde = await CreerMondeAsync(Enseignant);

        await Assert.ThrowsAsync<DomainException>(() => Evaluations.CreerEvaluationAsync(NouvelleEvaluation(monde, bareme: 0m), Ct));
        await Assert.ThrowsAsync<DomainException>(() => Evaluations.CreerEvaluationAsync(NouvelleEvaluation(monde, coefficient: -1m), Ct));
    }

    [Fact]
    public async Task Soumettre_et_valider_sont_gardes_par_leur_propre_droit_et_un_enseignant_ne_peut_pas_valider()
    {
        var monde = await CreerMondeAsync(Enseignant);

        await Evaluations.SoumettreEvaluationAsync(monde.EvaluationId, Ct);
        var ex = await Assert.ThrowsAsync<DomainException>(() => Evaluations.ValiderEvaluationAsync(monde.EvaluationId, Ct));

        Assert.Equal("Vous n'avez pas le droit de valider une évaluation. Demandez à un administrateur de le faire.", ex.Message);
        Assert.Equal(StatutEvaluationApi.Soumise, (await Evaluations.ObtenirEvaluationsAsync(Ct)).Single(e => e.Id == monde.EvaluationId).Statut);

        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir(null, monde.UtilisateurId, "Mariama Issa", Saisie);
        var refus = await Assert.ThrowsAsync<DomainException>(() => Evaluations.SoumettreEvaluationAsync(monde.EvaluationId, Ct));
        Assert.Equal("Vous n'avez pas le droit de soumettre une évaluation. Demandez à un administrateur de le faire.", refus.Message);
    }

    [Fact]
    public async Task Soumettre_puis_valider_est_consigne_une_fois_et_une_reprise_n_est_ni_refusee_ni_re_consignee()
    {
        var monde = await CreerMondeAsync(Direction);

        await Evaluations.SoumettreEvaluationAsync(monde.EvaluationId, Ct);
        await Evaluations.SoumettreEvaluationAsync(monde.EvaluationId, Ct);   // reprise : déjà soumise
        await Evaluations.ValiderEvaluationAsync(monde.EvaluationId, Ct);
        await Evaluations.ValiderEvaluationAsync(monde.EvaluationId, Ct);     // reprise : déjà validée
        await Evaluations.SoumettreEvaluationAsync(monde.EvaluationId, Ct);   // sans effet sur une évaluation validée

        Assert.Equal(StatutEvaluationApi.Validee, (await Evaluations.ObtenirEvaluationsAsync(Ct)).Single(e => e.Id == monde.EvaluationId).Statut);
        var traces = await LireAuditAsync(monde.EtablissementId);
        Assert.Equal(2, traces.Count);
        Assert.Equal(ActionsAudit.Soumission, traces[0].Action);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Evaluation"] = "Devoir 1", ["Statut"] = "Soumise" }), traces[0].NouvellesValeurs);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Statut"] = "Brouillon" }), traces[0].AnciennesValeurs);
        Assert.Equal(ActionsAudit.Validation, traces[1].Action);
        Assert.Equal(Json(new Dictionary<string, object?> { ["Evaluation"] = "Devoir 1", ["Statut"] = "Validée" }), traces[1].NouvellesValeurs);
    }

    [Fact]
    public async Task Valider_une_evaluation_pas_encore_soumise_est_refuse_avec_un_message_du_domaine()
    {
        var monde = await CreerMondeAsync(Direction);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Evaluations.ValiderEvaluationAsync(monde.EvaluationId, Ct));

        Assert.Equal("Seule une évaluation soumise peut être validée.", ex.Message);
    }

    // ----- Historique -----

    [Fact]
    public async Task L_historique_donne_les_auteurs_par_leur_nom_du_plus_recent_au_plus_ancien_et_se_filtre_par_eleve()
    {
        var monde = await CreerMondeAsync(Saisie);
        await Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 10m), Item(monde, monde.Eleve2, 8m)], Ct);
        await Task.Delay(20, Ct);
        await Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 14m)], Ct);

        var tout = await Historique.ObtenirHistoriqueAsync(monde.EvaluationId, null, 50, Ct);
        var seulEleve1 = await Historique.ObtenirHistoriqueAsync(monde.EvaluationId, monde.Eleve1, 50, Ct);

        Assert.Equal(3, tout.Count);
        Assert.Equal(ActionsJournalNotes.Modification, tout[0].Action);
        Assert.Equal(10m, tout[0].AncienneValeur);
        Assert.Equal(14m, tout[0].NouvelleValeur);
        Assert.All(tout, e => Assert.Equal("Mariama Issa", e.NomAuteur));
        Assert.Equal(2, seulEleve1.Count);
        Assert.All(seulEleve1, e => Assert.Equal(monde.Eleve1, e.EleveId));
    }

    [Fact]
    public async Task L_historique_est_borne_et_un_auteur_inconnu_du_poste_n_est_jamais_montre_par_son_identifiant()
    {
        var monde = await CreerMondeAsync(Saisie);
        await Notes.EnregistrerNotesLotAsync([Item(monde, monde.Eleve1, 10m)], Ct);
        var note = Assert.Single(await LireNotesAsync(monde.EvaluationId));
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            contexte.JournalAuditNotes.Add(new JournalAuditNotes(monde.EtablissementId, note.Id, ActionsJournalNotes.Modification, Guid.NewGuid(), DateTime.UtcNow.AddMinutes(5), 10m, 11m, null));
            await contexte.SaveChangesAsync(Ct);
        }

        var bornee = await Historique.ObtenirHistoriqueAsync(monde.EvaluationId, null, 1, Ct);

        var entree = Assert.Single(bornee);
        Assert.Equal("Utilisateur inconnu", entree.NomAuteur);
    }

    [Fact]
    public async Task L_historique_d_une_evaluation_sans_note_est_vide()
    {
        var monde = await CreerMondeAsync(Saisie);

        Assert.Empty(await Historique.ObtenirHistoriqueAsync(monde.EvaluationId, null, 50, Ct));
    }
}
