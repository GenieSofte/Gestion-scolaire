using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfClasseRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfClasseRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid niveauClasseId, Guid anneeScolaireId)> CreerPrerequisAsync()
    {
        await using var contexte = _fixture.CreerContexte();

        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test référentiel", Secteur.Public);
        contexte.Etablissements.Add(etablissement);

        var niveau = new NiveauClasse(etablissement.Id, "6ème", Cycle.College);
        contexte.NiveauxClasses.Add(niveau);

        var anneeScolaire = new AnneeScolaire(
            etablissement.Id, "2026-2027",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc));
        contexte.AnneesScolaires.Add(anneeScolaire);

        await contexte.SaveChangesAsync();
        return (etablissement.Id, niveau.Id, anneeScolaire.Id);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retrouve_la_classe_avec_ses_enums()
    {
        var (etablissementId, niveauClasseId, anneeScolaireId) = await CreerPrerequisAsync();

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfClasseRepository(contexte);
            depot.Ajouter(new Classe(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General));
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfClasseRepository(contexte);
            var classes = await depot.ObtenirToutesAsync(etablissementId, CancellationToken.None);

            var classe = Assert.Single(classes);
            Assert.Equal("6ème A", classe.Nom);
            Assert.Equal(Cycle.College, classe.Cycle);
            Assert.Equal(TypeEnseignement.General, classe.TypeEnseignement);
        }
    }

    [Fact]
    public async Task Ajouter_refuse_un_niveau_de_classe_inexistant()
    {
        var (etablissementId, _, anneeScolaireId) = await CreerPrerequisAsync();

        await using var contexte = _fixture.CreerContexte();
        var depot = new EfClasseRepository(contexte);
        depot.Ajouter(new Classe(etablissementId, "Classe orpheline", Guid.NewGuid(), anneeScolaireId, Cycle.College, TypeEnseignement.General));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexte.SaveChangesAsync());
    }
}
