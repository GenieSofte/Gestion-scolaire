using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfEvaluationRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfEvaluationRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid periodeId, Guid classeId, Guid matiereId, Guid enseignantId, Guid typeEvaluationId)> CreerDependancesAsync()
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

        contexte.Etablissements.Add(etablissement);
        contexte.AnneesScolaires.Add(anneeScolaire);
        contexte.NiveauxClasses.Add(niveauClasse);
        contexte.Classes.Add(classe);
        contexte.Matieres.Add(matiere);
        contexte.StatutsEnseignants.Add(statutEnseignant);
        contexte.Enseignants.Add(enseignant);
        contexte.TypesEvaluation.Add(typeEvaluation);
        contexte.PeriodesNotation.Add(periode);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, periode.Id, classe.Id, matiere.Id, enseignant.Id, typeEvaluation.Id);
    }

    [Fact]
    public async Task Ajouter_puis_relecture_conserve_les_5_FK_et_lenum_statut()
    {
        var (etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId) = await CreerDependancesAsync();

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfEvaluationRepository(contexte);
            var evaluation = new Evaluation(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId,
                "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), 20, 1);
            depot.Ajouter(evaluation);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var relue = await contexte.Evaluations.SingleAsync(e => e.EtablissementId == etablissementId);

            Assert.Equal(periodeId, relue.PeriodeId);
            Assert.Equal(classeId, relue.ClasseId);
            Assert.Equal(matiereId, relue.MatiereId);
            Assert.Equal(enseignantId, relue.EnseignantId);
            Assert.Equal(typeEvaluationId, relue.TypeEvaluationId);
            Assert.Equal(StatutEvaluation.Brouillon, relue.Statut);
        }
    }

    [Fact]
    public async Task La_contrainte_de_cle_etrangere_refuse_un_type_devaluation_inexistant()
    {
        var (etablissementId, periodeId, classeId, matiereId, enseignantId, _) = await CreerDependancesAsync();

        await using var contexte = _fixture.CreerContexte();
        var depot = new EfEvaluationRepository(contexte);
        var evaluation = new Evaluation(etablissementId, periodeId, classeId, matiereId, enseignantId, Guid.NewGuid(),
            "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc));
        depot.Ajouter(evaluation);

        await Assert.ThrowsAsync<DbUpdateException>(() => contexte.SaveChangesAsync());
    }
}
