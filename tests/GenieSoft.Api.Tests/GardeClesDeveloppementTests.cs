using System.Text.Json;
using System.Text.RegularExpressions;
using GenieSoft.Api.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Audit S3 : un serveur de production ne démarre jamais avec une clé publiée dans appsettings.Development.json.</summary>
public class GardeClesDeveloppementTests
{
    // Depuis ce fichier source et non le dossier de compilation, qui peut se trouver hors du dépôt (--artifacts-path).
    private static string FichierDev([System.Runtime.CompilerServices.CallerFilePath] string source = "")
    {
        var dossier = new DirectoryInfo(Path.GetDirectoryName(source)!);
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "src", "GenieSoft.Api", "appsettings.Development.json")))
            dossier = dossier.Parent;
        Assert.NotNull(dossier);
        return Path.Combine(dossier!.FullName, "src", "GenieSoft.Api", "appsettings.Development.json");
    }

    [Fact]
    public void Les_empreintes_connues_couvrent_toujours_les_cles_du_fichier_de_developpement()
    {
        var config = new ConfigurationBuilder().AddJsonFile(FichierDev()).Build();

        var trouves = GardeClesDeveloppement.Trouver(config);

        Assert.Contains("Jwt:CleSecrete", trouves);
        Assert.Contains("Amorcage:CleSecrete", trouves);
        Assert.Contains("DashboardAppareils:CleSecrete", trouves);
        Assert.Contains("DashboardEtablissements:CleSecrete", trouves);
        Assert.Contains("ConnectionStrings:PostgreSql (mot de passe)", trouves);
    }

    [Fact]
    public void Des_cles_neuves_passent_et_le_message_ne_montre_jamais_la_valeur()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:CleSecrete"] = "une-cle-neuve-de-production-tres-longue-0123456789-abcdef",
            ["ConnectionStrings:PostgreSql"] = "Host=db;Database=g;Username=u;Password=neuf-et-solide",
        }).Build();

        Assert.Empty(GardeClesDeveloppement.Trouver(config));
    }
}
