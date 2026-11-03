using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Salaires des enseignants (spec 2026-11-03) : la catégorie système arrive par la migration, sans aller-retour de synchronisation.</summary>
public class CategorieSalairesSeedTests
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Une_base_neuve_contient_la_categorie_systeme_des_salaires_et_la_table_du_salaire_prevu()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"salaires-{Guid.NewGuid():N}.db");
        try
        {
            await using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            GenieSoftLocalDbContext.MigrerOuCreer(contexte);

            var categorie = await contexte.CategoriesDepense.AsNoTracking().SingleAsync(c => c.Id == CategorieDepense.IdSalairesEnseignants, Ct);

            Assert.True(categorie.Systeme);
            Assert.Null(categorie.EtablissementId);
            Assert.Equal(CategorieDepense.NomSalairesEnseignants, categorie.Nom);
            Assert.Empty(await contexte.RemunerationsEnseignants.ToListAsync(Ct));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(chemin);
        }
    }
}
