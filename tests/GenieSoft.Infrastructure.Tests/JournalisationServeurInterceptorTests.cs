using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class JournalisationServeurInterceptorTests
{
    private readonly PostgreSqlFixture _fixture;

    public JournalisationServeurInterceptorTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private GenieSoftDbContext CreerContexteAvecIntercepteur() =>
        new(new DbContextOptionsBuilder<GenieSoftDbContext>()
            .UseNpgsql(_fixture.ChaineConnexion)
            .AddInterceptors(new JournalisationServeurInterceptor())
            .Options);

    [Fact]
    public async Task SaveChanges_journalise_automatiquement_un_utilisateur_ajoute_directement()
    {
        await using var contexteEtablissement = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexteEtablissement.Etablissements.Add(etablissement);
        await contexteEtablissement.SaveChangesAsync();

        await using var contexte = CreerContexteAvecIntercepteur();
        var utilisateur = new Utilisateur(etablissement.Id, "test.journal", "hash", "Test Journal");
        contexte.Utilisateurs.Add(utilisateur);

        await contexte.SaveChangesAsync();

        await using var contexteLecture = _fixture.CreerContexte();
        var changement = await contexteLecture.ChangementsServeur.SingleOrDefaultAsync(
            c => c.EnregistrementId == utilisateur.Id);

        Assert.NotNull(changement);
        Assert.Equal("utilisateur", changement!.NomTable);
        Assert.Equal("Creation", changement.TypeOperation);
        Assert.Equal(etablissement.Id, changement.EtablissementId);
    }
}
