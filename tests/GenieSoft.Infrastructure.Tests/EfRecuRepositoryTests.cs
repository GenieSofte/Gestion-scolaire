using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfRecuRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfRecuRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid eleveId)> CreerDependancesAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var statutEleve = new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, "MAT-100", "Fatouma", "Ali", new DateTime(2013, 4, 10, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);

        contexte.Etablissements.Add(etablissement);
        contexte.StatutsEleves.Add(statutEleve);
        contexte.Eleves.Add(eleve);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, eleve.Id);
    }

    [Fact]
    public async Task La_contrainte_unique_refuse_deux_recus_avec_le_meme_numero_dans_le_meme_etablissement()
    {
        var (etablissementId, eleveId) = await CreerDependancesAsync();

        await using var contexte1 = _fixture.CreerContexte();
        var depot1 = new EfRecuRepository(contexte1);
        depot1.Ajouter(new Recu(etablissementId, "REC-DUP", eleveId, null, 1000m, null, DateTime.UtcNow, null));
        await contexte1.SaveChangesAsync();

        await using var contexte2 = _fixture.CreerContexte();
        var depot2 = new EfRecuRepository(contexte2);
        depot2.Ajouter(new Recu(etablissementId, "REC-DUP", eleveId, null, 2000m, null, DateTime.UtcNow, null));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexte2.SaveChangesAsync());
    }

    [Fact]
    public async Task Ajouter_puis_relecture_conserve_les_champs()
    {
        var (etablissementId, eleveId) = await CreerDependancesAsync();
        Guid recuId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfRecuRepository(contexte);
            var recu = new Recu(etablissementId, "REC-200", eleveId, null, 15000m, "Frais de cantine", DateTime.UtcNow, null);
            recuId = recu.Id;
            depot.Ajouter(recu);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var relu = await contexte.Recus.SingleAsync(r => r.Id == recuId);
            Assert.Equal("REC-200", relu.NumeroRecu);
            Assert.Equal(15000m, relu.Montant);
            Assert.False(relu.Annule);
        }
    }
}
