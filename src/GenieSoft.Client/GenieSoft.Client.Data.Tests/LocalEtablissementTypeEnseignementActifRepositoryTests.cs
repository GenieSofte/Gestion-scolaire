using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEtablissementTypeEnseignementActifRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localtypeenseignementactif-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_filtre_par_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementA = Guid.NewGuid();
            var etablissementB = Guid.NewGuid();
            var repository = new LocalEtablissementTypeEnseignementActifRepository(contexte);
            repository.Ajouter(new EtablissementTypeEnseignementActif(etablissementA, TypeEnseignement.General));
            repository.Ajouter(new EtablissementTypeEnseignementActif(etablissementB, TypeEnseignement.Professionnel));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirTousAsync(etablissementA, TestContext.Current.CancellationToken);

            var recu = Assert.Single(resultat);
            Assert.Equal(TypeEnseignement.General, recu.TypeEnseignement);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParTypeAsync_retrouve_le_type_actif_correspondant_et_retourne_null_sinon()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalEtablissementTypeEnseignementActifRepository(contexte);
            var dateActivation = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var typeActif = new EtablissementTypeEnseignementActif(etablissementId, TypeEnseignement.General, dateActivation);
            repository.Ajouter(typeActif);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParTypeAsync(etablissementId, TypeEnseignement.General, TestContext.Current.CancellationToken);
            Assert.NotNull(trouve);
            Assert.Equal(typeActif.Id, trouve!.Id);
            Assert.Equal(dateActivation, trouve.DateActivation);

            var absent = await repository.ObtenirParTypeAsync(etablissementId, TypeEnseignement.Professionnel, TestContext.Current.CancellationToken);
            Assert.Null(absent);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
