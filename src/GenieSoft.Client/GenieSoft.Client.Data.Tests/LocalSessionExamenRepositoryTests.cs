using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalSessionExamenRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localsessionexamen-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_la_session()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalSessionExamenRepository(contexte);
            var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());

            repository.Ajouter(session);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouvee = await repository.ObtenirParIdAsync(session.Id, etablissementId, TestContext.Current.CancellationToken);
            Assert.NotNull(trouvee);
            Assert.Equal(session.Id, trouvee!.Id);
            Assert.Equal(TypeExamen.Bepc, trouvee.Type);
            Assert.Equal(EtapeSessionExamen.ListeConstituee, trouvee.Etape);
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
            var repository = new LocalSessionExamenRepository(contexte);
            repository.Ajouter(new SessionExamen(etablissementA, TypeExamen.Bepc, Guid.NewGuid()));
            repository.Ajouter(new SessionExamen(etablissementB, TypeExamen.Baccalaureat, Guid.NewGuid()));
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
}
