using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Microsoft.Data.Sqlite;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Avant de rattacher un poste à une école (2026-10-28) : sa base ne doit pas déjà contenir une autre école.</summary>
public class ContenuPosteLocalTests : IDisposable
{
    private readonly string _chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-contenu-{Guid.NewGuid()}.db");
    private readonly GenieSoftLocalDbContext _contexte;

    public ContenuPosteLocalTests()
    {
        _contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(_chemin));
        _contexte.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _contexte.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(_chemin);
    }

    private async Task<Etablissement> AjouterEcoleAsync(string nom)
    {
        var ecole = new Etablissement(Guid.NewGuid(), nom, Secteur.Prive);
        _contexte.Etablissements.Add(ecole);
        await _contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        return ecole;
    }

    [Fact]
    public async Task Une_base_neuve_accepte_n_importe_quelle_ecole()
    {
        Assert.Null(await ContenuPosteLocal.TrouverAutreEcoleAsync(_contexte, Guid.NewGuid(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task La_meme_ecole_peut_etre_rattachee_de_nouveau()
    {
        var ecole = await AjouterEcoleAsync("Complexe Scolaire Le Sahel");

        Assert.Null(await ContenuPosteLocal.TrouverAutreEcoleAsync(_contexte, ecole.Id, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Une_autre_ecole_deja_presente_est_nommee()
    {
        await AjouterEcoleAsync("Complexe Scolaire Le Sahel");

        var autre = await ContenuPosteLocal.TrouverAutreEcoleAsync(_contexte, Guid.NewGuid(), TestContext.Current.CancellationToken);

        Assert.Equal(new AutreEcoleSurLePoste("Complexe Scolaire Le Sahel"), autre);
    }

    [Fact]
    public async Task Les_comptes_d_une_autre_ecole_suffisent_a_bloquer()
    {
        _contexte.Utilisateurs.Add(new Utilisateur(Guid.NewGuid(), "admin.sahel", "hash", "Aminata Souleymane"));
        await _contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var autre = await ContenuPosteLocal.TrouverAutreEcoleAsync(_contexte, Guid.NewGuid(), TestContext.Current.CancellationToken);

        Assert.Equal(new AutreEcoleSurLePoste(null), autre);
    }
}
