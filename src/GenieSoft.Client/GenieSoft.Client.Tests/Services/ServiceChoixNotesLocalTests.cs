using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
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

/// <summary>Neutraliser une note et annuler une évaluation sur une VRAIE base SQLite locale (RAPPORT.md §120) : la note ou l'évaluation reste en base,
/// marquée, avec son motif, son auteur et sa date ; tout est consigné (journal des notes, journal d'audit) dans la même sauvegarde ; les droits sont ceux
/// de la matrice (l'enseignant avant le verrouillage, la direction ensuite) ; plus aucune saisie sur ce qui est neutralisé ou annulé. Chaque test crée son
/// propre établissement : la base locale de test est PARTAGÉE, rien n'est supposé de son contenu.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceChoixNotesLocalTests : IDisposable
{
    public ServiceChoixNotesLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceChoixNotesLocal Choix = new();
    private static readonly ServiceNotesLocal Notes = new();
    private static readonly ServiceEvaluationsLocal Evaluations = new();

    private static readonly string[] Enseignant = [CodesPermission.NoteCreer, CodesPermission.NoteModifier, CodesPermission.EvaluationModifier];
    private static readonly string[] Direction = [CodesPermission.NoteCreer, CodesPermission.NoteModifier, CodesPermission.EvaluationModifier, CodesPermission.EvaluationValider];

    private sealed record Monde(Guid EtablissementId, Guid UtilisateurId, Guid EvaluationId, Guid NoteId, Guid Eleve1, Guid Eleve2);

    /// <summary>Une évaluation « Devoir 1 » sur 20 avec deux élèves ; seul le premier a une note (12). <paramref name="statut"/> : brouillon, soumise ou validée.</summary>
    private static async Task<Monde> CreerMondeAsync(string[] permissions, StatutEvaluation statut = StatutEvaluation.Brouillon)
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
        var type = new TypeEvaluation($"D{Guid.NewGuid():N}"[..8], "Devoir", false, etablissement.Id);
        contexte.TypesEvaluation.Add(type);

        var actif = new StatutEleve($"A{Guid.NewGuid():N}"[..10], "Actif", false, etablissement.Id, true);
        contexte.StatutsEleves.Add(actif);
        var eleves = new[] { "Aminata", "Boubacar" }
            .Select((prenom, i) => new Eleve(etablissement.Id, $"M{Guid.NewGuid():N}"[..10], prenom, "Souleymane", new DateTime(2012, 1, 1 + i), actif.Id, "Féminin", "Niamey", null, null, null))
            .ToList();
        contexte.Eleves.AddRange(eleves);

        var evaluation = new Evaluation(etablissement.Id, periode.Id, classe.Id, matiere.Id, enseignant.Id, type.Id, "Devoir 1", new DateTime(2026, 10, 14), 20m, 1m);
        if (statut != StatutEvaluation.Brouillon)
        {
            evaluation.Soumettre(utilisateur.Id, DateTime.UtcNow);
        }

        if (statut == StatutEvaluation.Validee)
        {
            evaluation.Valider(utilisateur.Id, DateTime.UtcNow);
        }

        contexte.Evaluations.Add(evaluation);
        var note = new Note(etablissement.Id, evaluation.Id, eleves[0].Id, 12m, false, utilisateur.Id);
        contexte.Notes.Add(note);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Mariama Issa", permissions);
        return new Monde(etablissement.Id, utilisateur.Id, evaluation.Id, note.Id, eleves[0].Id, eleves[1].Id);
    }

    private static async Task<Note> LireNoteAsync(Guid id)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.Notes.AsNoTracking().SingleAsync(n => n.Id == id, Ct);
    }

    private static async Task<Evaluation> LireEvaluationAsync(Guid id)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.Evaluations.AsNoTracking().SingleAsync(e => e.Id == id, Ct);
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

    // =====================================================================================================
    // Neutraliser / rétablir une note
    // =====================================================================================================

    [Fact]
    public async Task Neutraliser_une_note_la_garde_en_base_avec_son_motif_son_auteur_et_la_consigne_au_journal_des_notes()
    {
        var monde = await CreerMondeAsync(Enseignant);

        await Choix.NeutraliserNoteAsync(monde.NoteId, "Fraude", Ct);

        var note = await LireNoteAsync(monde.NoteId);
        Assert.True(note.Neutralisee);
        Assert.Equal(12m, note.Valeur);
        Assert.Equal("Fraude", note.MotifNeutralisation);
        Assert.Equal(monde.UtilisateurId, note.NeutraliseePar);
        Assert.NotNull(note.DateNeutralisation);
        var entree = Assert.Single(await LireJournalNotesAsync(monde.EtablissementId));
        Assert.Equal(ActionsJournalNotes.Neutralisation, entree.Action);
        Assert.Equal(12m, entree.AncienneValeur);
        Assert.Equal(12m, entree.NouvelleValeur);
        Assert.Equal("Fraude", entree.Motif);
        Assert.Equal(monde.UtilisateurId, entree.EffectuePar);
    }

    [Fact]
    public async Task Le_motif_est_obligatoire_et_rien_n_est_ecrit_sans_lui()
    {
        var monde = await CreerMondeAsync(Enseignant);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Choix.NeutraliserNoteAsync(monde.NoteId, "   ", Ct));

        Assert.Equal("Le motif de la neutralisation est obligatoire.", erreur.Message);
        Assert.False((await LireNoteAsync(monde.NoteId)).Neutralisee);
        Assert.Empty(await LireJournalNotesAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Retablir_une_note_la_remet_dans_les_moyennes_et_garde_le_motif_initial_au_journal()
    {
        var monde = await CreerMondeAsync(Enseignant);
        await Choix.NeutraliserNoteAsync(monde.NoteId, "Erreur de saisie", Ct);

        await Choix.RetablirNoteAsync(monde.NoteId, Ct);

        var note = await LireNoteAsync(monde.NoteId);
        Assert.False(note.Neutralisee);
        Assert.Null(note.MotifNeutralisation);
        var journal = await LireJournalNotesAsync(monde.EtablissementId);
        Assert.Equal([ActionsJournalNotes.Neutralisation, ActionsJournalNotes.Retablissement], journal.Select(j => j.Action));
        Assert.Equal("Neutralisation levée (motif initial : Erreur de saisie)", journal[1].Motif);
    }

    [Fact]
    public async Task Une_note_deja_neutralisee_ou_pas_neutralisee_est_refusee_avec_son_message()
    {
        var monde = await CreerMondeAsync(Enseignant);
        var pasNeutralisee = await Assert.ThrowsAsync<DomainException>(() => Choix.RetablirNoteAsync(monde.NoteId, Ct));
        await Choix.NeutraliserNoteAsync(monde.NoteId, "Fraude", Ct);
        var dejaNeutralisee = await Assert.ThrowsAsync<DomainException>(() => Choix.NeutraliserNoteAsync(monde.NoteId, "Dispense", Ct));

        Assert.Equal("Cette note n'est pas neutralisée.", pasNeutralisee.Message);
        Assert.Equal("Cette note est déjà neutralisée.", dejaNeutralisee.Message);
    }

    [Fact]
    public async Task Une_note_introuvable_est_refusee()
    {
        var monde = await CreerMondeAsync(Enseignant);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Choix.NeutraliserNoteAsync(Guid.NewGuid(), "Fraude", Ct));

        Assert.Equal("Note introuvable.", erreur.Message);
        Assert.False((await LireNoteAsync(monde.NoteId)).Neutralisee);
    }

    [Fact]
    public async Task Sans_le_droit_de_modifier_une_note_rien_n_est_neutralise()
    {
        var monde = await CreerMondeAsync([CodesPermission.NoteCreer]);

        var erreur = await Assert.ThrowsAnyAsync<Exception>(() => Choix.NeutraliserNoteAsync(monde.NoteId, "Fraude", Ct));

        Assert.Equal(GardeDroits.MessageRefus("neutraliser une note"), erreur.Message);
        Assert.False((await LireNoteAsync(monde.NoteId)).Neutralisee);
    }

    [Fact]
    public async Task Une_fois_l_evaluation_verrouillee_seule_la_direction_neutralise_et_retablit()
    {
        var monde = await CreerMondeAsync(Enseignant, StatutEvaluation.Validee);
        var refus = await Assert.ThrowsAnyAsync<Exception>(() => Choix.NeutraliserNoteAsync(monde.NoteId, "Fraude", Ct));
        Assert.Equal("Une fois l'évaluation verrouillée, seule la direction peut neutraliser ou rétablir une note.", refus.Message);

        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir(null, monde.UtilisateurId, "Mariama Issa", Direction);
        await Choix.NeutraliserNoteAsync(monde.NoteId, "Fraude", Ct, MotDePasse);
        Assert.True((await LireNoteAsync(monde.NoteId)).Neutralisee);

        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir(null, monde.UtilisateurId, "Mariama Issa", Enseignant);
        var refusRetablir = await Assert.ThrowsAnyAsync<Exception>(() => Choix.RetablirNoteAsync(monde.NoteId, Ct));
        Assert.Equal("Une fois l'évaluation verrouillée, seule la direction peut neutraliser ou rétablir une note.", refusRetablir.Message);
    }

    [Fact]
    public async Task Une_note_neutralisee_ne_se_modifie_plus_par_la_saisie_mais_reste_lue_avec_son_motif()
    {
        var monde = await CreerMondeAsync(Enseignant);
        await Choix.NeutraliserNoteAsync(monde.NoteId, "Fraude", Ct);

        var modification = await Assert.ThrowsAsync<DomainException>(() => Notes.ModifierNoteAsync(monde.NoteId, new ModifierNoteApiRequest(15m, false, "Correction"), Ct));
        var lot = await Assert.ThrowsAsync<DomainException>(() => Notes.EnregistrerNotesLotAsync([new NoteLotItemApiRequest(monde.EvaluationId, monde.Eleve1, 15m, false)], Ct));

        Assert.Equal("Cette note est neutralisée : rétablissez-la avant de la modifier.", modification.Message);
        Assert.Equal("Cette note est neutralisée : rétablissez-la avant de la modifier.", lot.Message);
        var lue = Assert.Single(await Notes.ObtenirNotesAsync(Ct), n => n.Id == monde.NoteId);
        Assert.True(lue.Neutralisee);
        Assert.Equal("Fraude", lue.MotifNeutralisation);
        Assert.Equal(12m, lue.Valeur);
    }

    // =====================================================================================================
    // Annuler / rétablir une évaluation
    // =====================================================================================================

    [Fact]
    public async Task Annuler_une_evaluation_la_garde_en_base_avec_son_motif_et_la_consigne_au_journal_d_audit()
    {
        var monde = await CreerMondeAsync(Enseignant);

        await Choix.AnnulerEvaluationAsync(monde.EvaluationId, "  Sujet diffusé avant l'épreuve  ", Ct);

        var evaluation = await LireEvaluationAsync(monde.EvaluationId);
        Assert.True(evaluation.Annulee);
        Assert.Equal("Sujet diffusé avant l'épreuve", evaluation.MotifAnnulation);
        Assert.Equal(monde.UtilisateurId, evaluation.AnnuleePar);
        Assert.Equal(StatutEvaluation.Brouillon, evaluation.Statut);
        var audit = Assert.Single(await LireAuditAsync(monde.EtablissementId));
        Assert.Equal(ActionsAudit.Annulation, audit.Action);
        Assert.Equal(nameof(Evaluation), audit.TypeEntite);
        Assert.Equal(monde.EvaluationId, audit.EntiteId);
        Assert.Contains("Sujet diffus", audit.NouvellesValeurs); // le « é » est échappé en JSON
        var lue = Assert.Single(await Evaluations.ObtenirEvaluationsAsync(Ct), e => e.Id == monde.EvaluationId);
        Assert.True(lue.Annulee);
        Assert.Equal("Sujet diffusé avant l'épreuve", lue.MotifAnnulation);
    }

    [Fact]
    public async Task Le_motif_d_annulation_est_obligatoire()
    {
        var monde = await CreerMondeAsync(Enseignant);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Choix.AnnulerEvaluationAsync(monde.EvaluationId, " ", Ct));

        Assert.StartsWith("Le motif de l'annulation est obligatoire", erreur.Message);
        Assert.False((await LireEvaluationAsync(monde.EvaluationId)).Annulee);
        Assert.Empty(await LireAuditAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Retablir_une_evaluation_la_remet_dans_les_moyennes_et_le_journalise()
    {
        var monde = await CreerMondeAsync(Enseignant);
        await Choix.AnnulerEvaluationAsync(monde.EvaluationId, "Faite par erreur", Ct);

        await Choix.RetablirEvaluationAsync(monde.EvaluationId, Ct);

        var evaluation = await LireEvaluationAsync(monde.EvaluationId);
        Assert.False(evaluation.Annulee);
        Assert.Null(evaluation.MotifAnnulation);
        var audit = await LireAuditAsync(monde.EtablissementId);
        Assert.Equal([ActionsAudit.Annulation, ActionsAudit.Restauration], audit.Select(a => a.Action));
        Assert.Contains("Faite par erreur", audit[1].AnciennesValeurs);
    }

    [Fact]
    public async Task L_enseignant_annule_un_brouillon_la_direction_le_reste()
    {
        var soumise = await CreerMondeAsync(Enseignant, StatutEvaluation.Soumise);
        var refus = await Assert.ThrowsAnyAsync<Exception>(() => Choix.AnnulerEvaluationAsync(soumise.EvaluationId, "Faite par erreur", Ct));
        Assert.Equal("Seule la direction peut annuler ou rétablir une évaluation soumise ou verrouillée.", refus.Message);

        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir(null, soumise.UtilisateurId, "Mariama Issa", Direction);
        await Choix.AnnulerEvaluationAsync(soumise.EvaluationId, "Faite par erreur", Ct);
        Assert.True((await LireEvaluationAsync(soumise.EvaluationId)).Annulee);

        var validee = await CreerMondeAsync(Direction, StatutEvaluation.Validee);
        await Choix.AnnulerEvaluationAsync(validee.EvaluationId, "Sujet diffusé", Ct, MotDePasse);
        Assert.True((await LireEvaluationAsync(validee.EvaluationId)).Annulee);
    }

    private const string MotDePasse = "Secret-1234567";

    /// <summary>RAPPORT.md §164 : sur une évaluation verrouillée, la direction doit RETAPER son mot de passe ; sans lui ou avec un faux, rien
    /// ne change, l'essai raté est compté (comme à la connexion) et noté au journal ; le bon mot de passe remet le compteur à zéro.</summary>
    [Fact]
    public async Task Sur_une_evaluation_verrouillee_annuler_ou_neutraliser_exige_le_mot_de_passe_retape()
    {
        var monde = await CreerMondeAsync(Direction, StatutEvaluation.Validee);

        var sans = await Assert.ThrowsAsync<DomainException>(() => Choix.AnnulerEvaluationAsync(monde.EvaluationId, "Sujet diffusé", Ct));
        var faux = await Assert.ThrowsAsync<DomainException>(() => Choix.NeutraliserNoteAsync(monde.NoteId, "Fraude", Ct, "mauvais"));
        Assert.Equal(ServiceReouvertureEvaluationLocal.MessageMotDePasseIncorrect, sans.Message);
        Assert.Equal(ServiceReouvertureEvaluationLocal.MessageMotDePasseIncorrect, faux.Message);
        Assert.False((await LireEvaluationAsync(monde.EvaluationId)).Annulee);
        Assert.False((await LireNoteAsync(monde.NoteId)).Neutralisee);

        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            Assert.Equal(2, (await contexte.Utilisateurs.AsNoTracking().SingleAsync(u => u.Id == monde.UtilisateurId, Ct)).TentativesEchec);
            Assert.Equal(2, await contexte.JournauxAudit.AsNoTracking().CountAsync(j => j.EntiteId == monde.EvaluationId && j.Action == ActionsAudit.ReouvertureRefusee, Ct));
        }

        await Choix.AnnulerEvaluationAsync(monde.EvaluationId, "Sujet diffusé", Ct, MotDePasse);
        Assert.True((await LireEvaluationAsync(monde.EvaluationId)).Annulee);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
            Assert.Equal(0, (await contexte.Utilisateurs.AsNoTracking().SingleAsync(u => u.Id == monde.UtilisateurId, Ct)).TentativesEchec);
    }

    [Fact]
    public async Task Sans_aucun_droit_sur_les_evaluations_rien_n_est_annule()
    {
        var monde = await CreerMondeAsync([CodesPermission.NoteCreer]);

        var erreur = await Assert.ThrowsAnyAsync<Exception>(() => Choix.AnnulerEvaluationAsync(monde.EvaluationId, "Faite par erreur", Ct));

        Assert.Equal(GardeDroits.MessageRefus("annuler une évaluation"), erreur.Message);
        Assert.False((await LireEvaluationAsync(monde.EvaluationId)).Annulee);
    }

    [Fact]
    public async Task Plus_aucune_saisie_sur_une_evaluation_annulee_et_elle_ne_se_soumet_plus()
    {
        var monde = await CreerMondeAsync([.. Direction, CodesPermission.EvaluationSoumettre]);
        await Choix.AnnulerEvaluationAsync(monde.EvaluationId, "Faite par erreur", Ct);
        var attendu = "L'évaluation « Devoir 1 » est annulée : ses notes ne peuvent plus être modifiées. Rétablissez-la d'abord.";

        var creation = await Assert.ThrowsAsync<DomainException>(() => Notes.CreerNoteAsync(new CreerNoteApiRequest(monde.EvaluationId, monde.Eleve2, 8m, false), Ct));
        var modification = await Assert.ThrowsAsync<DomainException>(() => Notes.ModifierNoteAsync(monde.NoteId, new ModifierNoteApiRequest(15m, false, null), Ct));
        var lot = await Assert.ThrowsAsync<DomainException>(() => Notes.EnregistrerNotesLotAsync([new NoteLotItemApiRequest(monde.EvaluationId, monde.Eleve2, 8m, false)], Ct));
        var soumission = await Assert.ThrowsAsync<DomainException>(() => Evaluations.SoumettreEvaluationAsync(monde.EvaluationId, Ct));

        Assert.Equal(attendu, creation.Message);
        Assert.Equal(attendu, modification.Message);
        Assert.Equal(attendu, lot.Message);
        Assert.Equal("Une évaluation annulée ne peut pas être soumise : rétablissez-la d'abord.", soumission.Message);

        await Choix.RetablirEvaluationAsync(monde.EvaluationId, Ct);
        await Notes.CreerNoteAsync(new CreerNoteApiRequest(monde.EvaluationId, monde.Eleve2, 8m, false), Ct);
    }
}
