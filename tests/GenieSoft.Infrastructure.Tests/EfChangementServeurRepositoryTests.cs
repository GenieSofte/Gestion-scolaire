using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfChangementServeurRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfChangementServeurRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private static ChangementServeur CreerChangement(Guid etablissementId) =>
        new(etablissementId, "eleve", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow);

    // ChangementServeur.EtablissementId porte une contrainte de clé étrangère
    // vers Etablissement (voir ChangementServeurConfiguration) — contrairement
    // au brief, qui utilisait un Guid.NewGuid() nu, il faut une ligne
    // Etablissement réellement persistée avant d'insérer un ChangementServeur,
    // sous peine de violer la FK (confirmé en exécutant ces tests contre le
    // vrai Postgres : Npgsql 23503 sur FK_changement_serveur_etablissement_etablissement_id).
    // Patron repris de EfNoteRepositoryTests.CreerDependancesAsync.
    private async Task<Guid> CreerEtablissementAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexte.Etablissements.Add(etablissement);
        await contexte.SaveChangesAsync();
        return etablissement.Id;
    }

    [Fact]
    public async Task ObtenirDepuisAsync_renvoie_au_plus_tailleMax_elements_meme_si_plus_existent()
    {
        var etablissementId = await CreerEtablissementAsync();
        await using (var contexte = _fixture.CreerContexte())
        {
            for (var i = 0; i < 5; i++)
            {
                contexte.ChangementsServeur.Add(CreerChangement(etablissementId));
            }
            await contexte.SaveChangesAsync(CancellationToken.None);
        }

        await using var lecture = _fixture.CreerContexte();
        var repository = new EfChangementServeurRepository(lecture);

        var resultat = await repository.ObtenirDepuisAsync(etablissementId, curseur: 0, tailleMax: 3, CancellationToken.None);

        Assert.Equal(3, resultat.Count);
    }

    [Fact]
    public async Task ObtenirDepuisAsync_renvoie_tous_les_elements_quand_il_y_en_a_moins_que_tailleMax()
    {
        var etablissementId = await CreerEtablissementAsync();
        await using (var contexte = _fixture.CreerContexte())
        {
            for (var i = 0; i < 2; i++)
            {
                contexte.ChangementsServeur.Add(CreerChangement(etablissementId));
            }
            await contexte.SaveChangesAsync(CancellationToken.None);
        }

        await using var lecture = _fixture.CreerContexte();
        var repository = new EfChangementServeurRepository(lecture);

        var resultat = await repository.ObtenirDepuisAsync(etablissementId, curseur: 0, tailleMax: 3, CancellationToken.None);

        Assert.Equal(2, resultat.Count);
    }

    [Fact]
    public async Task ObtenirDepuisAsync_reste_ordonne_par_numero_de_sequence_croissant_avec_pagination()
    {
        var etablissementId = await CreerEtablissementAsync();
        await using (var contexte = _fixture.CreerContexte())
        {
            for (var i = 0; i < 5; i++)
            {
                contexte.ChangementsServeur.Add(CreerChangement(etablissementId));
            }
            await contexte.SaveChangesAsync(CancellationToken.None);
        }

        await using var lecture = _fixture.CreerContexte();
        var repository = new EfChangementServeurRepository(lecture);

        var resultat = await repository.ObtenirDepuisAsync(etablissementId, curseur: 0, tailleMax: 3, CancellationToken.None);

        var numeros = resultat.Select(c => c.NumeroSequence).ToList();
        Assert.Equal(numeros.OrderBy(n => n).ToList(), numeros);
    }
}
