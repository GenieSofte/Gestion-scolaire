using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GenieSoft.Infrastructure.Security;

public sealed class PasswordHasher : IPasswordHasher
{
    /// <summary>AUDIT Z12 : 210 000 itérations (recommandation OWASP pour PBKDF2-SHA512) pour tout nouveau haché. Les anciens, à
    /// 100 000, restent vérifiables : le nombre d'itérations est lu dans le haché lui-même.</summary>
    public const int Iterations = 210_000;

    private readonly Microsoft.AspNetCore.Identity.PasswordHasher<Utilisateur> _interne =
        new(Options.Create(new PasswordHasherOptions { IterationCount = Iterations }));

    public string Hacher(string motDePasseClair) => _interne.HashPassword(null!, motDePasseClair);

    public bool Verifier(string motDePasseClair, string hash)
    {
        var resultat = _interne.VerifyHashedPassword(null!, hash, motDePasseClair);
        return resultat is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
