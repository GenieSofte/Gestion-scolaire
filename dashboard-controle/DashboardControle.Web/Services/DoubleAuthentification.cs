using System.Collections.Concurrent;
using System.Security.Claims;

namespace DashboardControle.Web.Services;

/// <summary>Sessions et règles de la connexion en deux étapes du dashboard (mot de passe, puis code de l'application d'authentification).</summary>
public static class DoubleAuthentification
{
    /// <summary>Session intermédiaire : mot de passe vérifié, code pas encore saisi. N'ouvre AUCUNE page protégée.</summary>
    public const string SchemaEtapeDeux = "EtapeDeux";

    /// <summary>Revendication posée sur la session complète une fois le code vérifié ; une session sans elle est refusée (sessions d'avant la 2FA).</summary>
    public const string RevendicationVerifiee = "double_authentification";

    /// <summary>Identifie une étape intermédiaire, pour compter ses essais.</summary>
    public const string RevendicationEtape = "etape_deux";

    public const int EssaisMax = 5;

    public static readonly TimeSpan DureeEtapeDeux = TimeSpan.FromMinutes(5);

    public static readonly TimeSpan DureeSession = TimeSpan.FromMinutes(30);

    public static ClaimsPrincipal PrincipalEtapeDeux(string nomUtilisateur) =>
        new(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, nomUtilisateur), new Claim(RevendicationEtape, Guid.NewGuid().ToString("N"))],
            SchemaEtapeDeux));
}

/// <summary>État en mémoire de la double authentification (une seule instance du dashboard, un seul opérateur) : dernier code accepté (un code ne
/// sert qu'une fois, même dans ses 30 secondes de validité) et essais manqués de chaque étape intermédiaire.</summary>
public sealed class RegistreDoubleAuthentification
{
    private readonly object _verrou = new();
    private readonly ConcurrentDictionary<string, int> _essaisManques = new();
    private long _dernierePeriodeAcceptee = long.MinValue;

    /// <summary>Vrai si cette période n'a jamais servi : elle est alors réservée (tout code de cette période ou d'une précédente sera refusé).</summary>
    public bool ReserverPeriode(long periode)
    {
        lock (_verrou)
        {
            if (periode <= _dernierePeriodeAcceptee) return false;
            _dernierePeriodeAcceptee = periode;
            return true;
        }
    }

    /// <returns>Le nombre d'essais manqués de cette étape, celui-ci compris.</returns>
    public int CompterEchec(string etape) => _essaisManques.AddOrUpdate(etape, 1, (_, n) => n + 1);

    public void Oublier(string etape) => _essaisManques.TryRemove(etape, out _);
}
