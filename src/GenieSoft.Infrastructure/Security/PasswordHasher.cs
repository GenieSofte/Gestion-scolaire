using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace GenieSoft.Infrastructure.Security;

public sealed class PasswordHasher : IPasswordHasher
{
    private readonly Microsoft.AspNetCore.Identity.PasswordHasher<Utilisateur> _interne = new();

    public string Hacher(string motDePasseClair) => _interne.HashPassword(null!, motDePasseClair);

    public bool Verifier(string motDePasseClair, string hash)
    {
        var resultat = _interne.VerifyHashedPassword(null!, hash, motDePasseClair);
        return resultat is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
