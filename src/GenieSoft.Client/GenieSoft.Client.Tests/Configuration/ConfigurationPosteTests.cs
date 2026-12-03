using System;
using System.IO;
using GenieSoft.Client.Configuration;
using Xunit;

namespace GenieSoft.Client.Tests.Configuration;

/// <summary>Préparation de l'installateur (2026-10-28) : le programme s'installe dans un dossier où l'utilisateur n'écrit pas. L'adresse de l'Api y
/// reste (livrée avec le programme) ; l'école du poste et les préférences vont dans le dossier de données, avec la base.</summary>
public sealed class ConfigurationPosteTests : IDisposable
{
    private readonly string _programme = Directory.CreateTempSubdirectory("geniesoft-programme-").FullName;
    private readonly string _donnees = Directory.CreateTempSubdirectory("geniesoft-donnees-").FullName;

    public void Dispose()
    {
        Directory.Delete(_programme, recursive: true);
        Directory.Delete(_donnees, recursive: true);
    }

    private void ParametresLivres(string json) => File.WriteAllText(Path.Combine(_programme, "client.settings.json"), json);

    [Fact]
    public void Un_poste_tout_juste_installe_n_est_rattache_a_aucune_ecole()
    {
        ParametresLivres("""{ "ApiBaseUrl": "https://api.exemple.test" }""");

        var configuration = ConfigurationClient.Charger(_programme, _donnees);

        Assert.Equal("https://api.exemple.test", configuration.ApiBaseUrl);
        Assert.False(configuration.EstRattache);
        Assert.Equal(Guid.Empty, configuration.EtablissementId);
    }

    [Fact]
    public void Le_rattachement_est_ecrit_dans_le_dossier_de_donnees_et_relu_au_lancement_suivant()
    {
        ParametresLivres("""{ "ApiBaseUrl": "https://api.exemple.test" }""");
        var ecole = Guid.NewGuid();

        ConfigurationClient.EnregistrerRattachement(_donnees, ecole);

        Assert.False(File.Exists(Path.Combine(_programme, "poste.json")));
        var relue = ConfigurationClient.Charger(_programme, _donnees);
        Assert.True(relue.EstRattache);
        Assert.Equal(ecole, relue.EtablissementId);
    }

    [Fact]
    public void Un_poste_configure_a_la_main_avant_l_installateur_garde_son_ecole()
    {
        var ecole = Guid.NewGuid();
        ParametresLivres($$"""{ "ApiBaseUrl": "https://api.exemple.test", "EtablissementId": "{{ecole}}" }""");

        Assert.Equal(ecole, ConfigurationClient.Charger(_programme, _donnees).EtablissementId);
    }

    [Fact]
    public void Le_rattachement_du_dossier_de_donnees_l_emporte_sur_l_ancien_reglage()
    {
        ParametresLivres($$"""{ "ApiBaseUrl": "https://api.exemple.test", "EtablissementId": "{{Guid.NewGuid()}}" }""");
        var ecole = Guid.NewGuid();
        ConfigurationClient.EnregistrerRattachement(_donnees, ecole);

        Assert.Equal(ecole, ConfigurationClient.Charger(_programme, _donnees).EtablissementId);
    }

    [Fact]
    public void Sans_parametres_livres_le_poste_reste_inutilisable_comme_avant()
    {
        Assert.Throws<FileNotFoundException>(() => ConfigurationClient.Charger(_programme, _donnees));
    }

    /// <summary>Tour de sécurité avant l'installateur (2026-10-28) : en http, mots de passe, jetons et données des élèves passeraient en
    /// clair sur le réseau.</summary>
    [Theory]
    [InlineData("http://api.exemple.test")]
    [InlineData("http://192.168.1.10:5139")]
    [InlineData("ftp://api.exemple.test")]
    [InlineData("api.exemple.test")]
    public void Une_adresse_de_serveur_non_chiffree_est_refusee(string adresse)
    {
        ParametresLivres($$"""{ "ApiBaseUrl": "{{adresse}}" }""");

        var erreur = Assert.Throws<InvalidDataException>(() => ConfigurationClient.Charger(_programme, _donnees));
        Assert.Contains("https://", erreur.Message);
    }

    [Theory]
    [InlineData("http://localhost:5139")]
    [InlineData("http://127.0.0.1:5139")]
    [InlineData("https://geniesoft-api.onrender.com")]
    public void Une_adresse_https_ou_le_serveur_local_de_developpement_est_acceptee(string adresse)
    {
        ParametresLivres($$"""{ "ApiBaseUrl": "{{adresse}}" }""");

        Assert.Equal(adresse, ConfigurationClient.Charger(_programme, _donnees).ApiBaseUrl);
    }

    [Fact]
    public void Les_preferences_sont_enregistrees_dans_le_dossier_de_donnees()
    {
        new PreferencesLocales("dark").Enregistrer(_donnees);

        Assert.False(File.Exists(Path.Combine(_programme, "preferences.json")));
        Assert.Equal("dark", PreferencesLocales.Charger(_programme, _donnees).Theme);
    }

    [Fact]
    public void Travail9b_la_couleur_de_barre_est_gardee_et_un_ancien_fichier_prend_le_bleu_nuit()
    {
        File.WriteAllText(Path.Combine(_donnees, "preferences.json"), """{ "Theme": "dark" }""");
        Assert.Equal("bleu-nuit", PreferencesLocales.Charger(_programme, _donnees).BarreLaterale);

        (PreferencesLocales.Charger(_programme, _donnees) with { BarreLaterale = "or" }).Enregistrer(_donnees);

        var relu = PreferencesLocales.Charger(_programme, _donnees);
        Assert.Equal(("dark", "or"), (relu.Theme, relu.BarreLaterale));
    }

    [Fact]
    public void Les_preferences_d_avant_l_installateur_sont_encore_lues()
    {
        File.WriteAllText(Path.Combine(_programme, "preferences.json"), """{ "Theme": "light" }""");

        Assert.Equal("light", PreferencesLocales.Charger(_programme, _donnees).Theme);
    }

    [Fact]
    public void Sans_preferences_le_theme_suit_le_systeme()
    {
        Assert.Equal("system", PreferencesLocales.Charger(_programme, _donnees).Theme);
    }
}
