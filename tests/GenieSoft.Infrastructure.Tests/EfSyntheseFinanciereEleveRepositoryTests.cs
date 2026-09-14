using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfSyntheseFinanciereEleveRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfSyntheseFinanciereEleveRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid eleveId)> CreerDependancesAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var statutEleve = new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, "MAT-101", "Boubacar", "Issa", new DateTime(2012, 6, 20, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);

        contexte.Etablissements.Add(etablissement);
        contexte.StatutsEleves.Add(statutEleve);
        contexte.Eleves.Add(eleve);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, eleve.Id);
    }

    [Fact]
    public async Task La_contrainte_unique_refuse_deux_syntheses_pour_le_meme_eleve()
    {
        var (etablissementId, eleveId) = await CreerDependancesAsync();

        await using var contexte1 = _fixture.CreerContexte();
        var depot1 = new EfSyntheseFinanciereEleveRepository(contexte1);
        depot1.Ajouter(new SyntheseFinanciereEleve(etablissementId, eleveId, 10000m, 0m, 10000m, StatutPaiementEleve.AJour));
        await contexte1.SaveChangesAsync();

        await using var contexte2 = _fixture.CreerContexte();
        var depot2 = new EfSyntheseFinanciereEleveRepository(contexte2);
        depot2.Ajouter(new SyntheseFinanciereEleve(etablissementId, eleveId, 20000m, 0m, 20000m, StatutPaiementEleve.AJour));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexte2.SaveChangesAsync());
    }

    [Fact]
    public async Task Recalculer_puis_relecture_conserve_les_nouvelles_valeurs()
    {
        var (etablissementId, eleveId) = await CreerDependancesAsync();
        Guid syntheseId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfSyntheseFinanciereEleveRepository(contexte);
            var synthese = new SyntheseFinanciereEleve(etablissementId, eleveId, 50000m, 0m, 50000m, StatutPaiementEleve.AJour);
            syntheseId = synthese.Id;
            depot.Ajouter(synthese);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var synthese = await contexte.SynthesesFinancieresEleve.SingleAsync(s => s.Id == syntheseId);
            synthese.Recalculer(50000m, 50000m, 0m, StatutPaiementEleve.Solde, DateTime.UtcNow);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var relue = await contexte.SynthesesFinancieresEleve.SingleAsync(s => s.Id == syntheseId);
            Assert.Equal(50000m, relue.TotalPaye);
            Assert.Equal(0m, relue.SoldeRestant);
            Assert.Equal(StatutPaiementEleve.Solde, relue.StatutPaiement);
        }
    }
}
