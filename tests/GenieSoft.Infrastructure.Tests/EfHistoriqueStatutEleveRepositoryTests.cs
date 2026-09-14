using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfHistoriqueStatutEleveRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfHistoriqueStatutEleveRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Ajouter_puis_relecture_conserve_DateCreation_mappee_sur_date_changement()
    {
        await using var contexte1 = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var statutEleve = new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, "MAT-002", "Ali", "Moussa", new DateTime(2011, 6, 1, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);
        contexte1.Etablissements.Add(etablissement);
        contexte1.StatutsEleves.Add(statutEleve);
        contexte1.Eleves.Add(eleve);
        await contexte1.SaveChangesAsync();

        var dateChangement = new DateTime(2026, 9, 6, 8, 30, 0, DateTimeKind.Utc);
        Guid entreeId;

        await using (var contexte2 = _fixture.CreerContexte())
        {
            var depot = new EfHistoriqueStatutEleveRepository(contexte2);
            var entree = new HistoriqueStatutEleve(etablissement.Id, eleve.Id, "INSCRIT", "SUSPENDU", dateChangement);
            entreeId = entree.Id;
            depot.Ajouter(entree);
            await contexte2.SaveChangesAsync();
        }

        await using (var contexte3 = _fixture.CreerContexte())
        {
            var relue = await contexte3.HistoriquesStatutsEleves.SingleAsync(h => h.Id == entreeId);

            Assert.Equal("INSCRIT", relue.AncienStatut);
            Assert.Equal("SUSPENDU", relue.NouveauStatut);
            Assert.Equal(dateChangement, relue.DateCreation);
            Assert.Null(relue.DateModification);
        }
    }
}
