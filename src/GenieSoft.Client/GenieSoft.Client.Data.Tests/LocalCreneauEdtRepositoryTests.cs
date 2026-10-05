using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalCreneauEdtRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localcreneau-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_le_creneau()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalCreneauEdtRepository(contexte);
            var creneau = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                jourSemaine: 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

            repository.Ajouter(creneau);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParIdAsync(creneau.Id, etablissementId, TestContext.Current.CancellationToken);
            Assert.NotNull(trouve);
            Assert.Equal(creneau.Id, trouve!.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirTousAsync_filtre_par_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementA = Guid.NewGuid();
            var etablissementB = Guid.NewGuid();
            var repository = new LocalCreneauEdtRepository(contexte);
            repository.Ajouter(new CreneauEdt(etablissementA, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9)));
            repository.Ajouter(new CreneauEdt(etablissementB, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9)));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirTousAsync(etablissementA, TestContext.Current.CancellationToken);
            Assert.Single(resultat);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    /// <summary>Même contrat qu'EfCreneauEdtRepository (Infrastructure, revue
    /// d'équipe du 2026-10-05, module Emploi du temps) : un créneau archivé
    /// (MarquerSupprime, hérité d'EntiteBase) ne doit plus jamais réapparaître
    /// — ni dans ObtenirTousAsync, ni dans ObtenirParIdAsync — sous peine de
    /// voir un créneau "supprimé" continuer d'occuper une case de la grille.</summary>
    [Fact]
    public async Task UnCreneauArchiveDisparaitDeObtenirTousEtDeObtenirParId()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalCreneauEdtRepository(contexte);
            var creneau = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
            repository.Ajouter(creneau);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            creneau.MarquerSupprime(null, DateTime.UtcNow);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var tous = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Empty(tous);

            var trouve = await repository.ObtenirParIdAsync(creneau.Id, etablissementId, TestContext.Current.CancellationToken);
            Assert.Null(trouve);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
