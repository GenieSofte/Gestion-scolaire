using GenieSoft.Client.Configuration;

namespace GenieSoft.Client.Tests.Services;

/// <summary>
/// Aide de test : redéfinit <see cref="ConfigurationClient.Actuelle"/> sans
/// passer par "client.settings.json", pour que les tests puissent choisir
/// l'établissement lu par ServiceAuthLocale.
/// </summary>
internal static class ConfigurationClientDeTest
{
    public static void DefinirEtablissement(Guid etablissementId) =>
        ConfigurationClient.DefinirPourLesTests(new ConfigurationClient
        {
            ApiBaseUrl = "http://localhost",
            EtablissementId = etablissementId,
        });
}
