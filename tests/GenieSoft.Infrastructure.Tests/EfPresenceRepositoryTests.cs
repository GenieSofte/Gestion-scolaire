using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfPresenceRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfPresenceRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid eleveId, Guid classeId)> CreerDependancesAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var statutEleve = new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);
        var niveauClasse = new NiveauClasse(etablissement.Id, "6e", Cycle.College);
        var anneeScolaire = new AnneeScolaire(etablissement.Id, "2025-2026", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc));
        var classe = new Classe(etablissement.Id, "6e A", niveauClasse.Id, anneeScolaire.Id, Cycle.College, TypeEnseignement.General);

        contexte.Etablissements.Add(etablissement);
        contexte.StatutsEleves.Add(statutEleve);
        contexte.Eleves.Add(eleve);
        contexte.NiveauxClasses.Add(niveauClasse);
        contexte.AnneesScolaires.Add(anneeScolaire);
        contexte.Classes.Add(classe);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, eleve.Id, classe.Id);
    }

    [Fact]
    public async Task Deux_presences_pour_le_meme_eleve_classe_date_sont_toutes_deux_persistees()
    {
        // La présence est enregistrée par session/cours : plusieurs présences pour le même
        // (élève, classe, date) sont valides (une par créneau de cours ce jour-là).
        var (etablissementId, eleveId, classeId) = await CreerDependancesAsync();
        var date = new DateTime(2026, 9, 7, 0, 0, 0, DateTimeKind.Utc);

        Guid presence1Id;
        Guid presence2Id;

        await using (var contexte1 = _fixture.CreerContexte())
        {
            var depot1 = new EfPresenceRepository(contexte1);
            var presence1 = new Presence(etablissementId, eleveId, classeId, date, StatutPresence.Present);
            presence1Id = presence1.Id;
            depot1.Ajouter(presence1);
            await contexte1.SaveChangesAsync();
        }

        await using (var contexte2 = _fixture.CreerContexte())
        {
            var depot2 = new EfPresenceRepository(contexte2);
            var presence2 = new Presence(etablissementId, eleveId, classeId, date, StatutPresence.Absent);
            presence2Id = presence2.Id;
            depot2.Ajouter(presence2);
            await contexte2.SaveChangesAsync();
        }

        await using var contexteLecture = _fixture.CreerContexte();
        var presences = await contexteLecture.Presences
            .Where(p => p.EleveId == eleveId && p.ClasseId == classeId && p.Date == date)
            .ToListAsync();

        Assert.Equal(2, presences.Count);
        Assert.Contains(presences, p => p.Id == presence1Id && p.Statut == StatutPresence.Present);
        Assert.Contains(presences, p => p.Id == presence2Id && p.Statut == StatutPresence.Absent);
    }

    [Fact]
    public async Task Ajouter_puis_relecture_conserve_les_champs()
    {
        var (etablissementId, eleveId, classeId) = await CreerDependancesAsync();
        Guid presenceId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfPresenceRepository(contexte);
            var presence = new Presence(etablissementId, eleveId, classeId, DateTime.UtcNow, StatutPresence.Retard);
            presenceId = presence.Id;
            depot.Ajouter(presence);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var relue = await contexte.Presences.SingleAsync(p => p.Id == presenceId);
            Assert.Equal(StatutPresence.Retard, relue.Statut);
        }
    }

    [Fact]
    public async Task ObtenirTousAsync_et_ObtenirParIdAsync_excluent_les_presences_supprimees()
    {
        // Même gap structurel que §57 (EfCreneauEdtRepository) : filtre !EstSupprime
        // ajouté le 2026-10-05 (§58), jusqu'ici absent des deux méthodes de lecture.
        var (etablissementId, eleveId, classeId) = await CreerDependancesAsync();
        Guid presenceId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfPresenceRepository(contexte);
            var presence = new Presence(etablissementId, eleveId, classeId, DateTime.UtcNow, StatutPresence.Absent);
            presenceId = presence.Id;
            presence.MarquerSupprime(null, DateTime.UtcNow);
            depot.Ajouter(presence);
            await contexte.SaveChangesAsync();
        }

        await using var contexteLecture = _fixture.CreerContexte();
        var depotLecture = new EfPresenceRepository(contexteLecture);

        Assert.Null(await depotLecture.ObtenirParIdAsync(presenceId, etablissementId, CancellationToken.None));
        Assert.DoesNotContain(
            await depotLecture.ObtenirTousAsync(etablissementId, CancellationToken.None), p => p.Id == presenceId);
    }
}
