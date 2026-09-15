using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Persistence.Commun;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class RegistreEntitesSynchronisablesEfTests
{
    private readonly PostgreSqlFixture _fixture;

    public RegistreEntitesSynchronisablesEfTests(PostgreSqlFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task ObtenirParIdAsync_retrouve_une_entite_ajoutee_par_le_registre()
    {
        await using var contexteEtablissement = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test registre", Secteur.Public);
        contexteEtablissement.Etablissements.Add(etablissement);
        await contexteEtablissement.SaveChangesAsync();

        await using var contexteEcriture = _fixture.CreerContexte();
        var registre = new RegistreEntitesSynchronisablesEf(contexteEcriture);
        var role = new Role("TEST_ROLE", "Rôle de test", systeme: false, etablissement.Id);

        registre.Ajouter(role);
        await contexteEcriture.SaveChangesAsync();

        await using var contexteLecture = _fixture.CreerContexte();
        var registreLecture = new RegistreEntitesSynchronisablesEf(contexteLecture);
        var retrouve = await registreLecture.ObtenirParIdAsync("role", role.Id, CancellationToken.None);

        Assert.NotNull(retrouve);
        Assert.IsType<Role>(retrouve);
        Assert.Equal(role.Id, retrouve!.Id);
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_si_absent()
    {
        await using var contexte = _fixture.CreerContexte();
        var registre = new RegistreEntitesSynchronisablesEf(contexte);

        var retrouve = await registre.ObtenirParIdAsync("role", Guid.NewGuid(), CancellationToken.None);

        Assert.Null(retrouve);
    }
}
