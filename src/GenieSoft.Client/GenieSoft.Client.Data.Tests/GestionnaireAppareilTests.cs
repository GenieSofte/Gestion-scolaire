using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class GestionnaireAppareilTests
{
    private static string CreerDossierTemporaire()
    {
        var dossier = Path.Combine(Path.GetTempPath(), $"geniesoft-appareil-{Guid.NewGuid()}");
        Directory.CreateDirectory(dossier);
        return dossier;
    }

    [Fact]
    public void ObtenirOuGenererId_genere_un_nouvel_identifiant_si_aucun_fichier_n_existe()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var id = GestionnaireAppareil.ObtenirOuGenererId(dossier);
            Assert.NotEqual(Guid.Empty, id);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void ObtenirOuGenererId_retourne_le_meme_identifiant_a_chaque_appel()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var premierAppel = GestionnaireAppareil.ObtenirOuGenererId(dossier);
            var deuxiemeAppel = GestionnaireAppareil.ObtenirOuGenererId(dossier);

            Assert.Equal(premierAppel, deuxiemeAppel);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void ObtenirOuGenererId_regenere_un_identifiant_si_le_fichier_est_corrompu()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            File.WriteAllText(Path.Combine(dossier, "appareil-id.txt"), "pas-un-guid");

            var id = GestionnaireAppareil.ObtenirOuGenererId(dossier);

            Assert.NotEqual(Guid.Empty, id);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }
}
