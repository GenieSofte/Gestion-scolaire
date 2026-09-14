using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfEleveTuteurRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfEleveTuteurRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid eleveId, Guid tuteurId)> CreerDependancesAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var statutEleve = new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);
        var tuteur = new Tuteur(etablissement.Id, "Amadou", "Souley", "90112233");

        contexte.Etablissements.Add(etablissement);
        contexte.StatutsEleves.Add(statutEleve);
        contexte.Eleves.Add(eleve);
        contexte.Tuteurs.Add(tuteur);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, eleve.Id, tuteur.Id);
    }

    [Fact]
    public async Task La_contrainte_unique_refuse_deux_liaisons_pour_le_meme_couple_eleve_tuteur()
    {
        var (etablissementId, eleveId, tuteurId) = await CreerDependancesAsync();

        await using var contexte1 = _fixture.CreerContexte();
        var depot1 = new EfEleveTuteurRepository(contexte1);
        depot1.Ajouter(new EleveTuteur(etablissementId, eleveId, tuteurId));
        await contexte1.SaveChangesAsync();

        await using var contexte2 = _fixture.CreerContexte();
        var depot2 = new EfEleveTuteurRepository(contexte2);
        depot2.Ajouter(new EleveTuteur(etablissementId, eleveId, tuteurId, contactUrgence: true));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexte2.SaveChangesAsync());
    }

    [Fact]
    public async Task Ajouter_puis_relecture_conserve_lidentifiant_synthetique_et_les_deux_FK()
    {
        var (etablissementId, eleveId, tuteurId) = await CreerDependancesAsync();
        Guid liaisonId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfEleveTuteurRepository(contexte);
            var liaison = new EleveTuteur(etablissementId, eleveId, tuteurId, contactUrgence: true, ordrePriorite: 1);
            liaisonId = liaison.Id;
            depot.Ajouter(liaison);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var relue = await contexte.ElevesTuteurs.SingleAsync(e => e.Id == liaisonId);

            Assert.Equal(eleveId, relue.EleveId);
            Assert.Equal(tuteurId, relue.TuteurId);
            Assert.True(relue.ContactUrgence);
            Assert.Equal(1, relue.OrdrePriorite);
        }
    }
}
