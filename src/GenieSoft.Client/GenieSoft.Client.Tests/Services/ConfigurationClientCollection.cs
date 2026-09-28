using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Regroupe les tests qui mutent <see cref="GenieSoft.Client.Configuration.ConfigurationClient"/>
/// (état statique global, via <see cref="ConfigurationClientDeTest"/>) pendant du code
/// asynchrone qui lit <c>ConfigurationClient.Actuelle</c> : sans ce regroupement, xUnit
/// exécute les classes de test en parallèle et un test peut lire l'établissement défini
/// par un autre test en cours (donnée statique partagée, pas par test).</summary>
[CollectionDefinition("ConfigurationClient séquentiel", DisableParallelization = true)]
public class ConfigurationClientCollection;
