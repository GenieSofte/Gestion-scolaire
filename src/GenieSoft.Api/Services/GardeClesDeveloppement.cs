using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace GenieSoft.Api.Services;

/// <summary>Audit S3 : les clés de appsettings.Development.json sont dans git. Hors développement, le serveur refuse de démarrer
/// si l'une d'elles (ou le mot de passe PostgreSQL de développement) est réutilisée. Seules leurs empreintes SHA-256 sont ici ;
/// un test vérifie qu'elles correspondent toujours au fichier de développement.</summary>
public static partial class GardeClesDeveloppement
{
    /// <summary>Empreintes SHA-256 des secrets de développement connus.</summary>
    public static readonly IReadOnlySet<string> EmpreintesConnues = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "4169BB849B1429781A8BE7D9CCF3387C72903F97467AA8A61ED76B1CD6EEE325",
        "5A286F8FE2B374914D696FDF3A25C57C9261F1B064CB7BD0698AAA52BB10D049",
        "7AAA8D2FC21B7D6668C1DE16C7D08AAD61746AA22BF9BD8F38D8F6DC13CC1B2F",
        "8C9C513F5FF0661EEA27C1860B8AB2D7F7BB0AC737F63FD569EC24013047E2A4",
        "DD3FE8F6E50C891E7F8A1F085C77EC8FFC14600B6EAE655F0A284071A6C56AC3",
    };

    /// <summary>Réglages qui portent un secret.</summary>
    public static readonly string[] Reglages =
    [
        "Jwt:CleSecrete", "Amorcage:CleSecrete", "DashboardAppareils:CleSecrete", "DashboardEtablissements:CleSecrete",
        "DashboardEtablissements:CleSuspension", "DashboardEtablissements:CleReferentielPays", "DashboardEtablissements:CleRecuperation",
    ];

    [GeneratedRegex("(?:^|;)\\s*Password\\s*=\\s*([^;]*)", RegexOptions.IgnoreCase)]
    private static partial Regex MotDePasseConnexion();

    /// <summary>Empreinte SHA-256 (hexadécimal) d'une valeur.</summary>

    public static string Empreinte(string valeur) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(valeur)));

    /// <summary>Noms des réglages (jamais leurs valeurs) qui reprennent un secret de développement.</summary>
    public static IReadOnlyList<string> Trouver(IConfiguration configuration)
    {
        var trouves = new List<string>();
        foreach (var nom in Reglages)
        {
            var valeur = configuration[nom];
            if (!string.IsNullOrEmpty(valeur) && EmpreintesConnues.Contains(Empreinte(valeur))) trouves.Add(nom);
        }
        var connexion = configuration.GetConnectionString("PostgreSql");
        if (connexion is not null && MotDePasseConnexion().Match(connexion) is { Success: true } m
            && EmpreintesConnues.Contains(Empreinte(m.Groups[1].Value.Trim())))
            trouves.Add("ConnectionStrings:PostgreSql (mot de passe)");
        return trouves;
    }
}
