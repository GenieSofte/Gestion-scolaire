using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalRepositoriesTests
{
    private static GenieSoftLocalDbContext CreerContexte(out string cheminFichier)
    {
        cheminFichier = Path.Combine(Path.GetTempPath(), $"geniesoft-local-repos-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(cheminFichier));
        contexte.Database.EnsureCreated();
        return contexte;
    }

    [Fact]
    public async Task LocalUtilisateurRepository_retrouve_par_nom_utilisateur_et_etablissement()
    {
        using var contexte = CreerContexte(out var chemin);
        var etablissementId = Guid.NewGuid();
        var utilisateur = new Utilisateur(etablissementId, "test.local", "hash", "Nom Complet");
        var repo = new LocalUtilisateurRepository(contexte);
        repo.Ajouter(utilisateur);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var retrouve = await repo.ObtenirParNomUtilisateurAsync("test.local", etablissementId, TestContext.Current.CancellationToken);

        Assert.NotNull(retrouve);
        Assert.Equal(utilisateur.Id, retrouve!.Id);
        File.Delete(chemin);
    }

    [Fact]
    public async Task LocalPermissionRepository_retrouve_les_permissions_d_un_role()
    {
        using var contexte = CreerContexte(out var chemin);
        var repo = new LocalPermissionRepository(contexte);

        var permissions = await repo.ObtenirParRolesAsync(
            [GenieSoft.Persistence.Commun.Configurations.RoleConfiguration.IdRoleAdministrateur], TestContext.Current.CancellationToken);

        Assert.NotEmpty(permissions);
        File.Delete(chemin);
    }

    [Fact]
    public void LocalPasswordHasher_verifie_un_hash_qu_il_a_lui_meme_produit()
    {
        var hasher = new LocalPasswordHasher();
        var hash = hasher.Hacher("MotDePasseSolide123!");

        Assert.True(hasher.Verifier("MotDePasseSolide123!", hash));
        Assert.False(hasher.Verifier("MauvaisMotDePasse", hash));
    }

    [Fact]
    public void LocalDateTimeProvider_retourne_l_heure_actuelle_utc()
    {
        var horloge = new LocalDateTimeProvider();

        Assert.True((DateTime.UtcNow - horloge.Maintenant).Duration() < TimeSpan.FromSeconds(5));
    }
}
