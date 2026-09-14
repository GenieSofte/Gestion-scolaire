using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfCoefficientMatiereRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfCoefficientMatiereRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid matiereId, Guid niveauClasseId, Guid anneeScolaireId)> CreerDependancesAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var anneeScolaire = new AnneeScolaire(etablissement.Id, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9));
        var niveauClasse = new NiveauClasse(etablissement.Id, "6ème", Cycle.College);
        var matiere = new Matiere(etablissement.Id, "Mathématiques");

        contexte.Etablissements.Add(etablissement);
        contexte.AnneesScolaires.Add(anneeScolaire);
        contexte.NiveauxClasses.Add(niveauClasse);
        contexte.Matieres.Add(matiere);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, matiere.Id, niveauClasse.Id, anneeScolaire.Id);
    }

    [Fact]
    public async Task La_contrainte_unique_refuse_deux_coefficients_pour_le_meme_triplet_matiere_niveau_annee()
    {
        var (etablissementId, matiereId, niveauClasseId, anneeScolaireId) = await CreerDependancesAsync();

        await using var contexte1 = _fixture.CreerContexte();
        contexte1.CoefficientsMatiere.Add(new CoefficientMatiere(etablissementId, matiereId, niveauClasseId, anneeScolaireId, coefficient: 2));
        await contexte1.SaveChangesAsync();

        await using var contexte2 = _fixture.CreerContexte();
        contexte2.CoefficientsMatiere.Add(new CoefficientMatiere(etablissementId, matiereId, niveauClasseId, anneeScolaireId, coefficient: 3));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexte2.SaveChangesAsync());
    }
}
