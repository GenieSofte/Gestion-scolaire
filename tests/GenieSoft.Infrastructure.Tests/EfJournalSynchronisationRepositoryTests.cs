using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfJournalSynchronisationRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfJournalSynchronisationRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid appareilId)> CreerDependancesAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var appareil = new Appareil(etablissement.Id, "Tablette Direction", "android");

        contexte.Etablissements.Add(etablissement);
        contexte.Appareils.Add(appareil);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, appareil.Id);
    }

    [Fact]
    public async Task Terminer_met_a_jour_lappareil_et_persiste_apres_relecture_depuis_un_nouveau_contexte()
    {
        var (etablissementId, appareilId) = await CreerDependancesAsync();
        Guid journalId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfJournalSynchronisationRepository(contexte);
            var journal = new JournalSynchronisation(etablissementId, appareilId, DateTime.UtcNow);
            journalId = journal.Id;
            depot.Ajouter(journal);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var journal = await contexte.JournauxSynchronisation.SingleAsync(j => j.Id == journalId);
            var appareil = await contexte.Appareils.SingleAsync(a => a.Id == appareilId);
            var maintenant = DateTime.UtcNow;
            journal.Terminer(10, 5, maintenant, maintenant);
            appareil.MarquerSynchronise(maintenant, maintenant);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var journal = await contexte.JournauxSynchronisation.SingleAsync(j => j.Id == journalId);
            var appareil = await contexte.Appareils.SingleAsync(a => a.Id == appareilId);
            Assert.Equal(StatutSynchronisation.Terminee, journal.Statut);
            Assert.Equal(10, journal.EnregistrementsPousses);
            Assert.NotNull(appareil.DerniereSync);
        }
    }
}
