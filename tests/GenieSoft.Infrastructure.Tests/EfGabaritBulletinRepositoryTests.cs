using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfGabaritBulletinRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfGabaritBulletinRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task La_contrainte_unique_partielle_refuse_deux_gabarits_par_defaut_pour_le_meme_etablissement()
    {
        await using var contexteEtablissement = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexteEtablissement.Etablissements.Add(etablissement);
        await contexteEtablissement.SaveChangesAsync();

        await using var contexte1 = _fixture.CreerContexte();
        var depot1 = new EfGabaritBulletinRepository(contexte1);
        depot1.Ajouter(new GabaritBulletin("Gabarit A", null, null, null, parDefaut: true, systeme: false, etablissement.Id, false));
        await contexte1.SaveChangesAsync();

        await using var contexte2 = _fixture.CreerContexte();
        var depot2 = new EfGabaritBulletinRepository(contexte2);
        depot2.Ajouter(new GabaritBulletin("Gabarit B", null, null, null, parDefaut: true, systeme: false, etablissement.Id, false));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexte2.SaveChangesAsync());
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_gabarits_systeme_et_ceux_de_letablissement()
    {
        await using var contexteEtablissement = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test 2", Secteur.Public);
        contexteEtablissement.Etablissements.Add(etablissement);
        await contexteEtablissement.SaveChangesAsync();

        await using var contexteEcriture = _fixture.CreerContexte();
        var depotEcriture = new EfGabaritBulletinRepository(contexteEcriture);
        depotEcriture.Ajouter(new GabaritBulletin("Gabarit personnalisé", null, null, null, false, systeme: false, etablissement.Id, false));
        await contexteEcriture.SaveChangesAsync();

        await using var contexteLecture = _fixture.CreerContexte();
        var depotLecture = new EfGabaritBulletinRepository(contexteLecture);
        var resultat = await depotLecture.ObtenirTousAsync(etablissement.Id, CancellationToken.None);

        Assert.Contains(resultat, g => g.Nom == "Gabarit personnalisé");
        Assert.Contains(resultat, g => g.Nom == "Gabarit standard" && g.Systeme);
    }
}
