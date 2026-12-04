using GenieSoft.Client.Data;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Audit S4 : sous Linux/macOS, le dossier des données n'est ouvert qu'à son propriétaire.</summary>
public class DossierDonneesDroitsTests
{
    [Fact]
    public void Le_dossier_des_donnees_est_ferme_aux_autres_comptes()
    {
        if (OperatingSystem.IsWindows()) return; // droits du profil utilisateur
        var dossier = Directory.CreateTempSubdirectory("geniesoft-droits-").FullName;
        try
        {
            File.SetUnixFileMode(dossier, (UnixFileMode)0b111_111_101); // 775, comme constaté sur un poste
            DossierDonneesLocal.RestreindreAuProprietaire(dossier);
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(dossier));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }
}
