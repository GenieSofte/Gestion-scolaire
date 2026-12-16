using GenieSoft.Client.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>RAPPORT §226 : les tests du poste remplissaient la base de développement de l'utilisateur. Ce test échoue si un jour ils
/// visent de nouveau son dossier, par exemple si la redirection de <see cref="ConteneurDeTestInitialiseur"/> disparaît.</summary>
public sealed class IsolementDossierDonneesTests
{
    [Fact]
    public void Les_tests_n_ecrivent_jamais_dans_le_dossier_de_l_utilisateur()
    {
        var personnel = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GenieSoft");
        var dossier = DossierDonneesLocal.Resoudre();
        using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

        Assert.StartsWith(Path.Combine(Path.GetTempPath(), "geniesoft-tests-"), dossier, StringComparison.Ordinal);
        Assert.False(dossier.StartsWith(personnel, StringComparison.Ordinal), $"Les tests visent le dossier de l'utilisateur : {dossier}");
        Assert.StartsWith(dossier, contexte.Database.GetDbConnection().DataSource, StringComparison.Ordinal);
    }
}
