using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfJournalConflitRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfJournalConflitRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task ChangerStatut_vers_Resolu_persiste_resolu_le_et_resolu_par_apres_relecture()
    {
        Guid etablissementId;
        Guid conflitId;
        Guid resoluPar;

        await using (var contexte = _fixture.CreerContexte())
        {
            var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
            var utilisateur = new Utilisateur(etablissement.Id, "resolveur", "hash", "Résolveur Test");
            contexte.Etablissements.Add(etablissement);
            contexte.Utilisateurs.Add(utilisateur);
            await contexte.SaveChangesAsync();
            etablissementId = etablissement.Id;
            resoluPar = utilisateur.Id;

            var depot = new EfJournalConflitRepository(contexte);
            var conflit = new JournalConflit(etablissementId, "eleve", Guid.NewGuid(), null, null, "{\"champ\":\"nom\"}", DateTime.UtcNow);
            conflitId = conflit.Id;
            depot.Ajouter(conflit);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var conflit = await contexte.JournauxConflit.SingleAsync(c => c.Id == conflitId);
            conflit.ChangerStatut(StatutConflit.Resolu, resoluPar, DateTime.UtcNow);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var conflit = await contexte.JournauxConflit.SingleAsync(c => c.Id == conflitId);
            Assert.Equal(StatutConflit.Resolu, conflit.Statut);
            Assert.Equal(resoluPar, conflit.ResoluParId);
            Assert.NotNull(conflit.ResoluLe);
        }
    }

    [Fact]
    public async Task Supprimer_un_appareil_source_met_la_reference_a_null_grace_a_DeleteBehavior_SetNull()
    {
        Guid etablissementId;
        Guid appareilId;
        Guid conflitId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test 2", Secteur.Public);
            var appareil = new Appareil(etablissement.Id, "Tablette perdue", "android");
            contexte.Etablissements.Add(etablissement);
            contexte.Appareils.Add(appareil);
            await contexte.SaveChangesAsync();
            etablissementId = etablissement.Id;
            appareilId = appareil.Id;

            var depot = new EfJournalConflitRepository(contexte);
            var conflit = new JournalConflit(etablissementId, "eleve", Guid.NewGuid(), appareilId, null, null, DateTime.UtcNow);
            conflitId = conflit.Id;
            depot.Ajouter(conflit);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var appareil = await contexte.Appareils.SingleAsync(a => a.Id == appareilId);
            contexte.Appareils.Remove(appareil);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var conflit = await contexte.JournauxConflit.SingleAsync(c => c.Id == conflitId);
            Assert.Null(conflit.AppareilSource1Id);
        }
    }
}
