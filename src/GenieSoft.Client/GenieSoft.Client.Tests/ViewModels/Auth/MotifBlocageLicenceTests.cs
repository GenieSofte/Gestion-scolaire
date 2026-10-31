using System.Net.Http;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Auth;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

/// <summary>Chaque cause d'échec de la vérification de licence a son propre message (RAPPORT.md §98). Avant, tout — y compris une
/// erreur 500 du serveur — s'affichait « Reconnectez ce poste à internet » : l'utilisateur cherchait une panne de réseau inexistante.</summary>
public class MotifBlocageLicenceTests
{
    [Fact]
    public void Un_refus_du_serveur_est_le_seul_cas_ou_le_titre_dit_poste_non_autorise()
    {
        var motif = MotifBlocageLicence.Refuse();

        Assert.Equal("Poste non autorisé", motif.Titre);
        Assert.Equal(MotifBlocageLicence.MessageRefus, motif.Message);
        Assert.Contains("Contactez le support", motif.Message);
    }

    [Fact]
    public void Une_coupure_de_reseau_demande_de_reconnecter_le_poste_a_internet()
    {
        var motif = MotifBlocageLicence.Depuis(new HttpRequestException("Connection refused (localhost:5000)"));

        Assert.Equal(MotifBlocageLicence.TitreVerificationImpossible, motif.Titre);
        // Signalé le 2026-10-31 : un serveur qui démarre coupe aussi la connexion, le message ne doit pas accuser le seul poste.
        Assert.StartsWith("Impossible de joindre le serveur.", motif.Message);
        Assert.Contains("le serveur est peut-être en train de démarrer", motif.Message);
    }

    [Fact]
    public void Un_delai_depasse_parle_d_un_serveur_trop_lent_et_pas_d_internet()
    {
        var motif = MotifBlocageLicence.Depuis(new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout"));

        Assert.Equal(MotifBlocageLicence.TitreVerificationImpossible, motif.Titre);
        Assert.Contains("trop de temps", motif.Message);
        Assert.DoesNotContain("internet", motif.Message);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(404)]
    [InlineData(400)]
    [InlineData(409)]
    public void Une_erreur_du_serveur_donne_son_code_et_ne_parle_pas_d_internet(int code)
    {
        var motif = MotifBlocageLicence.Depuis(new AppelApiEchoueException("L'Api a répondu avec une erreur.", code));

        Assert.Equal(MotifBlocageLicence.TitreVerificationImpossible, motif.Titre);
        Assert.Contains($"(code {code})", motif.Message);
        Assert.Contains("en indiquant ce code", motif.Message);
        Assert.DoesNotContain("internet", motif.Message);
    }

    [Theory]
    [InlineData(502)]
    [InlineData(503)]
    [InlineData(504)]
    public void Un_hebergeur_qui_redemarre_est_presente_comme_momentanement_indisponible(int code)
    {
        var motif = MotifBlocageLicence.Depuis(new AppelApiEchoueException("<html>Bad Gateway</html>", code));

        Assert.Contains("momentanément indisponible", motif.Message);
        Assert.Contains($"(code {code})", motif.Message);
        Assert.Contains("une ou deux minutes", motif.Message);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    public void Une_session_non_reconnue_demande_de_se_reconnecter_a_internet_puis_a_GenieSoft(int code)
    {
        var motif = MotifBlocageLicence.Depuis(new AppelApiEchoueException("Votre session a expiré.", code));

        Assert.Equal(MotifBlocageLicence.TitreVerificationImpossible, motif.Titre);
        Assert.Contains("confirmer votre connexion", motif.Message);
        Assert.Contains("internet", motif.Message);
    }

    [Fact]
    public void Trop_de_demandes_invite_a_patienter()
    {
        var motif = MotifBlocageLicence.Depuis(new AppelApiEchoueException("Too Many Requests", 429));

        Assert.Contains("trop de demandes", motif.Message);
        Assert.Contains("Patientez", motif.Message);
    }

    [Fact]
    public void Sans_code_HTTP_aucun_code_n_est_affiche_et_le_support_n_est_pas_invite_a_en_demander_un()
    {
        var motif = MotifBlocageLicence.Depuis(new AppelApiEchoueException("Réponse locale."));

        Assert.DoesNotContain("code", motif.Message);
        Assert.Contains("contactez le support", motif.Message);
        Assert.DoesNotContain("en indiquant ce code", motif.Message);
    }

    [Fact]
    public void Une_erreur_inattendue_est_nommee_comme_telle()
    {
        var motif = MotifBlocageLicence.Depuis(new InvalidOperationException("Réponse vide de l'Api de statut de licence."));

        Assert.Equal(MotifBlocageLicence.TitreVerificationImpossible, motif.Titre);
        Assert.Equal(MotifBlocageLicence.MessageErreurInattendue, motif.Message);
    }

    [Theory]
    [InlineData("Npgsql.PostgresException: 23505: duplicate key value violates unique constraint \"PK_appareil\"")]
    [InlineData("System.Text.Json.JsonException: '<' is an invalid start of a value.")]
    [InlineData("SQLite Error 14: 'unable to open database file'")]
    public void Le_texte_technique_de_l_exception_n_est_jamais_affiche(string texteTechnique)
    {
        Exception[] exceptions =
        [
            new AppelApiEchoueException(texteTechnique, 500),
            new AppelApiEchoueException(texteTechnique),
            new HttpRequestException(texteTechnique),
            new TaskCanceledException(texteTechnique),
            new InvalidOperationException(texteTechnique),
        ];

        foreach (var exception in exceptions)
        {
            var motif = MotifBlocageLicence.Depuis(exception);

            Assert.DoesNotContain("Npgsql", motif.Message);
            Assert.DoesNotContain("23505", motif.Message);
            Assert.DoesNotContain("Json", motif.Message);
            Assert.DoesNotContain("SQLite", motif.Message);
            Assert.DoesNotContain("Exception", motif.Message);
        }
    }
}
