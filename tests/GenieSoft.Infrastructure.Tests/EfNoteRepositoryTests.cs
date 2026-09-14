using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfNoteRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfNoteRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid evaluationId, Guid eleveId)> CreerDependancesAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var anneeScolaire = new AnneeScolaire(etablissement.Id, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9));
        var niveauClasse = new NiveauClasse(etablissement.Id, "6ème", Cycle.College);
        var classe = new Classe(etablissement.Id, "6ème A", niveauClasse.Id, anneeScolaire.Id, Cycle.College, TypeEnseignement.General);
        var matiere = new Matiere(etablissement.Id, "Mathématiques");
        var statutEnseignant = new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null);
        var enseignant = new Enseignant(etablissement.Id, "Amadou", "Ibrahim", statutEnseignant.Id);
        var typeEvaluation = new TypeEvaluation("DEVOIR", "Devoir", systeme: true, etablissementId: null);
        var periode = new PeriodeNotation(etablissement.Id, anneeScolaire.Id, "1er trimestre", DateTime.UtcNow, DateTime.UtcNow.AddMonths(3));
        var evaluation = new Evaluation(etablissement.Id, periode.Id, classe.Id, matiere.Id, enseignant.Id, typeEvaluation.Id,
            "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc));
        var statutEleve = new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);

        contexte.Etablissements.Add(etablissement);
        contexte.AnneesScolaires.Add(anneeScolaire);
        contexte.NiveauxClasses.Add(niveauClasse);
        contexte.Classes.Add(classe);
        contexte.Matieres.Add(matiere);
        contexte.StatutsEnseignants.Add(statutEnseignant);
        contexte.Enseignants.Add(enseignant);
        contexte.TypesEvaluation.Add(typeEvaluation);
        contexte.PeriodesNotation.Add(periode);
        contexte.Evaluations.Add(evaluation);
        contexte.StatutsEleves.Add(statutEleve);
        contexte.Eleves.Add(eleve);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, evaluation.Id, eleve.Id);
    }

    private async Task<Guid> CreerUtilisateurAsync(Guid etablissementId)
    {
        await using var contexte = _fixture.CreerContexte();
        var utilisateur = new Utilisateur(etablissementId, "j.dupont", "hash-fictif", "Jean Dupont");
        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync();
        return utilisateur.Id;
    }

    [Fact]
    public async Task La_contrainte_unique_refuse_deux_notes_pour_le_meme_couple_evaluation_eleve()
    {
        var (etablissementId, evaluationId, eleveId) = await CreerDependancesAsync();

        await using var contexte1 = _fixture.CreerContexte();
        contexte1.Notes.Add(new Note(etablissementId, evaluationId, eleveId, valeur: 12));
        await contexte1.SaveChangesAsync();

        await using var contexte2 = _fixture.CreerContexte();
        contexte2.Notes.Add(new Note(etablissementId, evaluationId, eleveId, valeur: 15));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexte2.SaveChangesAsync());
    }

    [Fact]
    public async Task Modifier_puis_relecture_conserve_la_nouvelle_valeur_et_lentree_daudit_est_persistee()
    {
        var (etablissementId, evaluationId, eleveId) = await CreerDependancesAsync();
        var maintenant = new DateTime(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);
        var modifiePar = await CreerUtilisateurAsync(etablissementId);
        Guid noteId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var note = new Note(etablissementId, evaluationId, eleveId, valeur: 12);
            noteId = note.Id;
            contexte.Notes.Add(note);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var noteRepo = new EfNoteRepository(contexte);
            var journalRepo = new EfJournalAuditNotesRepository(contexte);
            var note = await noteRepo.ObtenirParIdAsync(noteId, etablissementId, CancellationToken.None);
            note!.Modifier(14, absent: false, modifiePar: modifiePar, maintenant: maintenant);
            journalRepo.Ajouter(new JournalAuditNotes(etablissementId, noteId, "modification", modifiePar, maintenant, 12, 14, "Erreur de saisie"));
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var noteRelue = await contexte.Notes.SingleAsync(n => n.Id == noteId);
            var entreeAudit = await contexte.JournalAuditNotes.SingleAsync(j => j.NoteId == noteId);

            Assert.Equal(14, noteRelue.Valeur);
            Assert.Equal(modifiePar, noteRelue.ModifiePar);
            Assert.Equal(12, entreeAudit.AncienneValeur);
            Assert.Equal(14, entreeAudit.NouvelleValeur);
            Assert.Equal("Erreur de saisie", entreeAudit.Motif);
        }
    }
}
