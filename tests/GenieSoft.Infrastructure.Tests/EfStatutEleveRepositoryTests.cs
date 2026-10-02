using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

/// <summary>
/// RAPPORT.md §39.10 : EfStatutEleveRepository.ObtenirTousAsync ne filtrait
/// pas EstSupprime (seul repository de référence du projet dans ce cas —
/// Matiere/NiveauClasse/... le font tous via `!x.EstSupprime`) — un doublon
/// marqué supprimé via MarquerSupprime() continuait d'apparaître partout,
/// y compris dans le menu Statut de "Nouvel élève" côté client.
/// </summary>
[Collection("PostgreSql")]
public class EfStatutEleveRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfStatutEleveRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<Guid> CreerEtablissementAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexte.Etablissements.Add(etablissement);
        await contexte.SaveChangesAsync();
        return etablissement.Id;
    }

    [Fact]
    public async Task ObtenirTousAsync_exclut_un_statut_marque_supprime()
    {
        var etablissementId = await CreerEtablissementAsync();

        await using var contexteEcriture = _fixture.CreerContexte();
        var doublon = new StatutEleve("ACTIF-TEST", "Actif (doublon)", systeme: false, etablissementId);
        doublon.MarquerSupprime(supprimePar: null, DateTime.UtcNow);
        contexteEcriture.StatutsEleves.Add(doublon);
        contexteEcriture.StatutsEleves.Add(new StatutEleve("ACTIF-TEST-2", "Actif", systeme: false, etablissementId));
        await contexteEcriture.SaveChangesAsync();

        await using var contexteLecture = _fixture.CreerContexte();
        var repository = new EfStatutEleveRepository(contexteLecture);
        var statuts = await repository.ObtenirTousAsync(etablissementId, CancellationToken.None);

        Assert.DoesNotContain(statuts, s => s.Code == "ACTIF-TEST");
        Assert.Contains(statuts, s => s.Code == "ACTIF-TEST-2");
    }
}
