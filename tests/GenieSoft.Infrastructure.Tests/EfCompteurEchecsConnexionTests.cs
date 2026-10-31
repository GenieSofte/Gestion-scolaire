using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

/// <summary>AUDIT Z2 et Z3 : chaque échec simultané est compté, et un verrouillage expiré remet le compteur à zéro.</summary>
[Collection("PostgreSql")]
public class EfCompteurEchecsConnexionTests
{
    private static readonly TimeSpan Duree = TimeSpan.FromMinutes(15);
    private readonly PostgreSqlFixture _fixture;

    public EfCompteurEchecsConnexionTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<Guid> CreerUtilisateurAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École compteur", Secteur.Public);
        contexte.Etablissements.Add(etablissement);
        var utilisateur = new Utilisateur(etablissement.Id, "compteur." + Guid.NewGuid().ToString("N")[..8], "hash", "Compteur");
        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync();
        return utilisateur.Id;
    }

    private async Task<Utilisateur> LireAsync(Guid id)
    {
        await using var contexte = _fixture.CreerContexte();
        return await contexte.Utilisateurs.AsNoTracking().SingleAsync(u => u.Id == id);
    }

    [Fact]
    public async Task Vingt_echecs_simultanes_sont_tous_comptes_et_verrouillent_le_compte()
    {
        var id = await CreerUtilisateurAsync();
        var maintenant = DateTime.UtcNow;

        await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
        {
            await using var contexte = _fixture.CreerContexte();
            await new EfCompteurEchecsConnexion(contexte).EnregistrerEchecAsync(id, maintenant, 5, Duree, CancellationToken.None);
        }));

        var utilisateur = await LireAsync(id);
        Assert.Equal(20, utilisateur.TentativesEchec);
        Assert.True(utilisateur.EstVerrouille(maintenant.AddMinutes(1)));
    }

    [Fact]
    public async Task Un_echec_apres_expiration_du_verrou_repart_de_un()
    {
        var id = await CreerUtilisateurAsync();
        var debut = DateTime.UtcNow;
        await using (var contexte = _fixture.CreerContexte())
        {
            var compteur = new EfCompteurEchecsConnexion(contexte);
            for (var i = 0; i < 5; i++) await compteur.EnregistrerEchecAsync(id, debut, 5, Duree, CancellationToken.None);
        }

        var apres = debut.AddMinutes(16);
        await using (var contexte = _fixture.CreerContexte())
            await new EfCompteurEchecsConnexion(contexte).EnregistrerEchecAsync(id, apres, 5, Duree, CancellationToken.None);

        var utilisateur = await LireAsync(id);
        Assert.Equal(1, utilisateur.TentativesEchec);
        Assert.False(utilisateur.EstVerrouille(apres));
    }
}
