using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfBulletinRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfBulletinRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid inscriptionId, Guid periodeId, Guid eleveId, Guid classeId)> CreerDependancesAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var statutEleve = new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, "MAT-201", "Halima", "Souley", new DateTime(2011, 5, 10, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);
        var niveauClasse = new NiveauClasse(etablissement.Id, "6e", Cycle.College);
        var anneeScolaire = new AnneeScolaire(etablissement.Id, "2025-2026", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc));
        var classe = new Classe(etablissement.Id, "6e A", niveauClasse.Id, anneeScolaire.Id, Cycle.College, TypeEnseignement.General);
        var periode = new PeriodeNotation(etablissement.Id, anneeScolaire.Id, "Trimestre 1", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        var inscription = new Inscription(etablissement.Id, eleve.Id, anneeScolaire.Id, classe.Id, TypeInscription.Nouvelle);

        contexte.Etablissements.Add(etablissement);
        contexte.StatutsEleves.Add(statutEleve);
        contexte.Eleves.Add(eleve);
        contexte.Add(niveauClasse);
        contexte.Add(anneeScolaire);
        contexte.Add(classe);
        contexte.Add(periode);
        contexte.Add(inscription);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, inscription.Id, periode.Id, eleve.Id, classe.Id);
    }

    [Fact]
    public async Task La_contrainte_unique_refuse_deux_bulletins_de_meme_version_pour_la_meme_inscription_et_periode()
    {
        var (etablissementId, inscriptionId, periodeId, eleveId, classeId) = await CreerDependancesAsync();

        await using var contexte1 = _fixture.CreerContexte();
        var depot1 = new EfBulletinRepository(contexte1);
        depot1.Ajouter(new Bulletin(etablissementId, inscriptionId, periodeId, eleveId, classeId, 1, StatutBulletin.Genere, null));
        await contexte1.SaveChangesAsync();

        await using var contexte2 = _fixture.CreerContexte();
        var depot2 = new EfBulletinRepository(contexte2);
        depot2.Ajouter(new Bulletin(etablissementId, inscriptionId, periodeId, eleveId, classeId, 1, StatutBulletin.Genere, null));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexte2.SaveChangesAsync());
    }

    [Fact]
    public async Task Publier_puis_relecture_depuis_un_nouveau_contexte_conserve_le_statut()
    {
        var (etablissementId, inscriptionId, periodeId, eleveId, classeId) = await CreerDependancesAsync();
        Guid bulletinId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfBulletinRepository(contexte);
            var bulletin = new Bulletin(etablissementId, inscriptionId, periodeId, eleveId, classeId, 1, StatutBulletin.Genere, null);
            bulletinId = bulletin.Id;
            depot.Ajouter(bulletin);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var bulletin = await contexte.Bulletins.SingleAsync(b => b.Id == bulletinId);
            bulletin.Publier(DateTime.UtcNow);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var relu = await contexte.Bulletins.SingleAsync(b => b.Id == bulletinId);
            Assert.Equal(StatutBulletin.Publie, relu.Statut);
            Assert.NotNull(relu.DateModification);
        }
    }
}
