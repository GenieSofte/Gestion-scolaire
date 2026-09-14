using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfUtilisateurRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfUtilisateurRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<Guid> CreerEtablissementDeTestAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexte.Etablissements.Add(etablissement);
        await contexte.SaveChangesAsync();
        return etablissement.Id;
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParNomUtilisateurAsync_retrouve_lutilisateur()
    {
        var etablissementId = await CreerEtablissementDeTestAsync();

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfUtilisateurRepository(contexte);
            depot.Ajouter(new Utilisateur(etablissementId, "test.utilisateur1", "hash", "Utilisateur Un"));
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfUtilisateurRepository(contexte);
            var trouve = await depot.ObtenirParNomUtilisateurAsync("test.utilisateur1", etablissementId, CancellationToken.None);

            Assert.NotNull(trouve);
            Assert.Equal("Utilisateur Un", trouve!.NomComplet);
        }
    }

    [Fact]
    public async Task La_contrainte_unique_refuse_deux_utilisateurs_de_meme_nom_dans_le_meme_etablissement()
    {
        var etablissementId = await CreerEtablissementDeTestAsync();

        await using var contexte1 = _fixture.CreerContexte();
        contexte1.Utilisateurs.Add(new Utilisateur(etablissementId, "test.utilisateur2", "hash", "Premier"));
        await contexte1.SaveChangesAsync();

        await using var contexte2 = _fixture.CreerContexte();
        contexte2.Utilisateurs.Add(new Utilisateur(etablissementId, "test.utilisateur2", "hash", "Second"));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexte2.SaveChangesAsync());
    }

    [Fact]
    public async Task Le_verrouillage_de_compte_est_persiste_et_relu_correctement()
    {
        var etablissementId = await CreerEtablissementDeTestAsync();
        var maintenant = new DateTime(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

        await using (var contexte = _fixture.CreerContexte())
        {
            var utilisateur = new Utilisateur(etablissementId, "test.utilisateur3", "hash", "Utilisateur Trois");
            for (var i = 0; i < 5; i++)
                utilisateur.EnregistrerEchecConnexion(maintenant, seuilTentatives: 5, dureeVerrouillage: TimeSpan.FromMinutes(15));

            contexte.Utilisateurs.Add(utilisateur);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var relu = await contexte.Utilisateurs.SingleAsync(u => u.NomUtilisateur == "test.utilisateur3");

            Assert.True(relu.EstVerrouille(maintenant));
            Assert.Equal(maintenant.AddMinutes(15), relu.VerrouilleJusquA);
        }
    }
}
