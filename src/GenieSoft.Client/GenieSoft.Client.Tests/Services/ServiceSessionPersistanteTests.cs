using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceSessionPersistanteTests
{
    private static string CreerDossierTemporaire()
    {
        var dossier = Path.Combine(Path.GetTempPath(), $"geniesoft-session-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dossier);
        return dossier;
    }

    [Fact]
    public async Task EnregistrerPuisLire_retourne_l_utilisateur_persiste()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var etablissementId = Guid.NewGuid();
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);
            var utilisateurId = Guid.NewGuid();
            var service = new ServiceSessionPersistante(dossier);

            await service.EnregistrerAsync(utilisateurId, TestContext.Current.CancellationToken);
            var lu = await service.LireAsync(TestContext.Current.CancellationToken);

            Assert.Equal(utilisateurId, lu);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task LireAsync_sans_fichier_persiste_retourne_null()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
            var service = new ServiceSessionPersistante(dossier);

            Assert.Null(await service.LireAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task LireAsync_d_un_autre_etablissement_efface_et_retourne_null()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
            var service = new ServiceSessionPersistante(dossier);
            await service.EnregistrerAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

            // Le poste change d'établissement rattaché (ex. réinstallation) : la session
            // persistée d'un autre établissement ne doit jamais être restaurée.
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());

            Assert.Null(await service.LireAsync(TestContext.Current.CancellationToken));
            Assert.Null(await service.LireAsync(TestContext.Current.CancellationToken)); // effacée : toujours null au 2e appel
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task Effacer_supprime_la_session_persistee()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
            var service = new ServiceSessionPersistante(dossier);
            await service.EnregistrerAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

            service.Effacer();

            Assert.Null(await service.LireAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task LireAsync_sur_un_fichier_corrompu_efface_et_retourne_null_sans_lever()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
            var service = new ServiceSessionPersistante(dossier);
            await service.EnregistrerAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

            await File.WriteAllTextAsync(Path.Combine(dossier, "session-persistante.dat"), "donnees-corrompues", TestContext.Current.CancellationToken);

            Assert.Null(await service.LireAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }
}
