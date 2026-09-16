using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local de PasswordHasher (Infrastructure.Security) — même
/// package (Microsoft.Extensions.Identity.Core), pour que les hash restent
/// vérifiables des deux côtés sans jamais diverger d'algorithme.</summary>
public sealed class LocalPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<Utilisateur> _interne = new();

    public string Hacher(string motDePasseClair) => _interne.HashPassword(null!, motDePasseClair);

    public bool Verifier(string motDePasseClair, string hash)
    {
        var resultat = _interne.VerifyHashedPassword(null!, hash, motDePasseClair);
        return resultat is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
