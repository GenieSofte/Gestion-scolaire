using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfHistoriquePresenceRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfHistoriquePresenceRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<Guid> CreerPresenceAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var statutEleve = new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);
        var niveauClasse = new NiveauClasse(etablissement.Id, "6e", Cycle.College);
        var anneeScolaire = new AnneeScolaire(etablissement.Id, "2025-2026", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc));
        var classe = new Classe(etablissement.Id, "6e A", niveauClasse.Id, anneeScolaire.Id, Cycle.College, TypeEnseignement.General);
        var presence = new Presence(etablissement.Id, eleve.Id, classe.Id, DateTime.UtcNow, StatutPresence.Absent);

        contexte.Etablissements.Add(etablissement);
        contexte.StatutsEleves.Add(statutEleve);
        contexte.Eleves.Add(eleve);
        contexte.NiveauxClasses.Add(niveauClasse);
        contexte.AnneesScolaires.Add(anneeScolaire);
        contexte.Classes.Add(classe);
        contexte.Presences.Add(presence);
        await contexte.SaveChangesAsync();

        return presence.Id;
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParPresenceAsync_retourne_les_lignes_la_plus_recente_dabord()
    {
        var presenceId = await CreerPresenceAsync();

        Guid etablissementReel;
        await using (var lecture = _fixture.CreerContexte())
        {
            etablissementReel = await lecture.Presences.Where(p => p.Id == presenceId).Select(p => p.EtablissementId).SingleAsync();
        }

        var ancien = DateTime.UtcNow.AddMinutes(-10);
        var recent = DateTime.UtcNow;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfHistoriquePresenceRepository(contexte);
            depot.Ajouter(new HistoriquePresence(
                etablissementReel, presenceId, TypeActionHistoriquePresence.Creation,
                null, StatutPresence.Absent, null, null, null, null, null, ancien));
            depot.Ajouter(new HistoriquePresence(
                etablissementReel, presenceId, TypeActionHistoriquePresence.Justification,
                null, null, null, null, StatutJustification.EnAttente, StatutJustification.Justifiee, null, recent));
            await contexte.SaveChangesAsync();
        }

        await using var contexteLecture = _fixture.CreerContexte();
        var depotLecture = new EfHistoriquePresenceRepository(contexteLecture);
        var lignes = await depotLecture.ObtenirParPresenceAsync(presenceId, etablissementReel, CancellationToken.None);

        Assert.Equal(2, lignes.Count);
        Assert.Equal(TypeActionHistoriquePresence.Justification, lignes[0].TypeAction);
        Assert.Equal(TypeActionHistoriquePresence.Creation, lignes[1].TypeAction);
    }

    [Fact]
    public async Task ObtenirParPresenceAsync_retourne_vide_pour_une_presence_sans_historique()
    {
        var presenceId = await CreerPresenceAsync();

        Guid etablissementReel;
        await using (var lecture = _fixture.CreerContexte())
        {
            etablissementReel = await lecture.Presences.Where(p => p.Id == presenceId).Select(p => p.EtablissementId).SingleAsync();
        }

        await using var contexte = _fixture.CreerContexte();
        var depot = new EfHistoriquePresenceRepository(contexte);
        var lignes = await depot.ObtenirParPresenceAsync(presenceId, etablissementReel, CancellationToken.None);

        Assert.Empty(lignes);
    }
}
