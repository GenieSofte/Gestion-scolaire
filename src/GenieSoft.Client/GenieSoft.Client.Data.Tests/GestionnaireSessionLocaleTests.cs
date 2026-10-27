using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class GestionnaireSessionLocaleTests
{
    /// <summary>Même jeton de test que JwtHelperTests — payload {"exp": 1999999999}.</summary>
    private const string JetonDeTest = "en-tete.eyJleHAiOjE5OTk5OTk5OTl9.signature";

    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-sessionlocale-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task EnregistrerAsync_puis_ObtenirAsync_retourne_la_session_mise_en_cache()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var utilisateurId = Guid.NewGuid();
            var gestionnaire = new GestionnaireSessionLocale(contexte);

            await gestionnaire.EnregistrerAsync(JetonDeTest, etablissementId, utilisateurId, TestContext.Current.CancellationToken);

            var session = await gestionnaire.ObtenirAsync(TestContext.Current.CancellationToken);
            Assert.NotNull(session);
            Assert.Equal(JetonDeTest, session!.Jeton);
            Assert.Equal(etablissementId, session.EtablissementId);
            Assert.Equal(utilisateurId, session.UtilisateurId);
            Assert.Equal(new DateTime(2033, 5, 18, 3, 33, 19, DateTimeKind.Utc), session.DateExpiration);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task EnregistrerAsync_remplace_toute_session_precedente()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var gestionnaire = new GestionnaireSessionLocale(contexte);
            await gestionnaire.EnregistrerAsync(JetonDeTest, Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);

            var nouvelEtablissementId = Guid.NewGuid();
            var nouvelUtilisateurId = Guid.NewGuid();
            await gestionnaire.EnregistrerAsync(JetonDeTest, nouvelEtablissementId, nouvelUtilisateurId, TestContext.Current.CancellationToken);

            Assert.Equal(1, await contexte.SessionsAuthentificationLocale.CountAsync(TestContext.Current.CancellationToken));
            var session = await gestionnaire.ObtenirAsync(TestContext.Current.CancellationToken);
            Assert.Equal(nouvelEtablissementId, session!.EtablissementId);
            Assert.Equal(nouvelUtilisateurId, session.UtilisateurId);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    /// <summary>La déconnexion efface le jeton gardé (2026-10-27) : sinon la personne suivante, connectée hors ligne, synchronisait ses
    /// changements avec le jeton du compte précédent.</summary>
    [Fact]
    public async Task Effacer_retire_la_session_mise_en_cache()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var gestionnaire = new GestionnaireSessionLocale(contexte);
            await gestionnaire.EnregistrerAsync(JetonDeTest, Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);

            gestionnaire.Effacer();

            Assert.Null(await gestionnaire.ObtenirAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirAsync_retourne_null_si_aucune_session_en_cache()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var session = await new GestionnaireSessionLocale(contexte).ObtenirAsync(TestContext.Current.CancellationToken);
            Assert.Null(session);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
