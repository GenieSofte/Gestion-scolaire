using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Common;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using GenieSoft.Persistence.Commun;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class PousserChangementsHandlerJournalisationTests
{
    private readonly PostgreSqlFixture _fixture;

    public PousserChangementsHandlerJournalisationTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private GenieSoftDbContext CreerContexteAvecIntercepteurs() =>
        new(new DbContextOptionsBuilder<GenieSoftDbContext>()
            .UseNpgsql(_fixture.ChaineConnexion)
            .AddInterceptors(new HorodatageChampsInterceptor(), new JournalisationServeurInterceptor())
            .Options);

    private static JsonElement VersJsonElement(object valeur) => JsonSerializer.SerializeToElement(valeur);

    [Fact]
    public async Task Handle_ne_produit_qu_une_seule_ligne_ChangementServeur_par_changement_pousse()
    {
        await using var contexteEtablissement = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexteEtablissement.Etablissements.Add(etablissement);
        var statut = new StatutEleve("ACTIF-JOURNAL", "Actif", systeme: false, etablissement.Id);
        contexteEtablissement.StatutsEleves.Add(statut);
        await contexteEtablissement.SaveChangesAsync();

        await using var contexte = CreerContexteAvecIntercepteurs();
        var handler = new PousserChangementsHandler(
            new RegistreEntitesSynchronisablesEf(contexte),
            new EfChangementServeurRepository(contexte),
            new EfJournalConflitRepository(contexte),
            new EfJournalAuditRepository(contexte),
            new EfUnitOfWork(contexte),
            new SystemDateTimeProvider());

        var enregistrementId = Guid.NewGuid();
        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(Eleve.EtablissementId)] = VersJsonElement(etablissement.Id),
                [nameof(Eleve.NumeroMatricule)] = VersJsonElement("NE-JOURNAL-TEST"),
                [nameof(Eleve.Prenom)] = VersJsonElement("Test"),
                [nameof(Eleve.Nom)] = VersJsonElement("Journal"),
                [nameof(Eleve.DateNaissance)] = VersJsonElement(new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
                [nameof(Eleve.StatutEleveId)] = VersJsonElement(statut.Id),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(Eleve.EtablissementId)] = DateTime.UtcNow,
                [nameof(Eleve.NumeroMatricule)] = DateTime.UtcNow,
                [nameof(Eleve.Prenom)] = DateTime.UtcNow,
                [nameof(Eleve.Nom)] = DateTime.UtcNow,
                [nameof(Eleve.DateNaissance)] = DateTime.UtcNow,
                [nameof(Eleve.StatutEleveId)] = DateTime.UtcNow,
            });

        var commande = new PousserChangementsCommand(etablissement.Id, Guid.NewGuid(), [changement]);
        await handler.Handle(commande, CancellationToken.None);

        await using var contexteLecture = _fixture.CreerContexte();
        var nombreDeChangements = await contexteLecture.ChangementsServeur
            .CountAsync(c => c.EnregistrementId == enregistrementId);

        Assert.Equal(1, nombreDeChangements);
    }
}
