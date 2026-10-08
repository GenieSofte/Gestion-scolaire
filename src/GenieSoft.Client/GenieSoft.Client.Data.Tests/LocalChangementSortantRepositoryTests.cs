using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalChangementSortantRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localchangementsortant-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirEnQuarantaineAsync_ne_retourne_que_les_elements_en_quarantaine()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalChangementSortantRepository(contexte);

            var enAttente = new ChangementSortant("eleve", Guid.NewGuid(), "Modification", "{}", "{}", DateTime.UtcNow);

            var enQuarantaine = new ChangementSortant("note", Guid.NewGuid(), "Creation", "{}", "{}", DateTime.UtcNow);
            enQuarantaine.EnregistrerRejet("colonne inconnue", maxTentatives: 3);
            enQuarantaine.EnregistrerRejet("colonne inconnue", maxTentatives: 3);
            enQuarantaine.EnregistrerRejet("colonne inconnue", maxTentatives: 3);

            contexte.ChangementsSortants.AddRange(enAttente, enQuarantaine);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirEnQuarantaineAsync(TestContext.Current.CancellationToken);

            var trouve = Assert.Single(resultat);
            Assert.Equal(enQuarantaine.Id, trouve.Id);
            Assert.Equal(3, trouve.NbTentatives);
            Assert.Equal("colonne inconnue", trouve.DerniereErreur);
            Assert.NotNull(trouve.DateQuarantaine);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirEnQuarantaineAsync_trie_du_plus_recent_au_plus_ancien()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalChangementSortantRepository(contexte);

            var ancien = new ChangementSortant("eleve", Guid.NewGuid(), "Modification", "{}", "{}", DateTime.UtcNow.AddDays(-2));
            ancien.EnregistrerRejet("erreur A", maxTentatives: 1);

            var recent = new ChangementSortant("note", Guid.NewGuid(), "Modification", "{}", "{}", DateTime.UtcNow.AddDays(-1));
            recent.EnregistrerRejet("erreur B", maxTentatives: 1);

            contexte.ChangementsSortants.AddRange(ancien, recent);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirEnQuarantaineAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, resultat.Count);
            Assert.Equal(recent.Id, resultat[0].Id);
            Assert.Equal(ancien.Id, resultat[1].Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    /// <summary>RAPPORT.md §78 — l'indicateur de synchronisation du pied de
    /// sidebar compte les changements "en vol" : ni déjà envoyés, ni en
    /// quarantaine.</summary>
    [Fact]
    public async Task ObtenirNombreEnAttenteAsync_exclut_les_envoyes_et_les_mis_en_quarantaine()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalChangementSortantRepository(contexte);

            var enAttente1 = new ChangementSortant("eleve", Guid.NewGuid(), "Modification", "{}", "{}", DateTime.UtcNow);
            var enAttente2 = new ChangementSortant("classe", Guid.NewGuid(), "Creation", "{}", "{}", DateTime.UtcNow);

            var dejaEnvoye = new ChangementSortant("eleve", Guid.NewGuid(), "Modification", "{}", "{}", DateTime.UtcNow);
            dejaEnvoye.MarquerEnvoye();

            var enQuarantaine = new ChangementSortant("note", Guid.NewGuid(), "Creation", "{}", "{}", DateTime.UtcNow);
            enQuarantaine.EnregistrerRejet("colonne inconnue", maxTentatives: 1);

            contexte.ChangementsSortants.AddRange(enAttente1, enAttente2, dejaEnvoye, enQuarantaine);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirNombreEnAttenteAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, resultat);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
