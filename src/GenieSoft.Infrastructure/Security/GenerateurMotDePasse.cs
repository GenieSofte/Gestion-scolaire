using System.Security.Cryptography;
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Infrastructure.Security;

/// <summary>Génère un mot de passe temporaire de 16 caractères via
/// <see cref="RandomNumberGenerator"/> (cryptographiquement sûr, contrairement
/// à <see cref="Random"/>) — alphabet sans caractères visuellement ambigus
/// (pas de 0/O, 1/l/I) puisque ce mot de passe est destiné à être relu et
/// retapé par un humain au moins une fois.</summary>
public sealed class GenerateurMotDePasse : IGenerateurMotDePasse
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789@#$%";
    private const int Longueur = 16;

    public string Generer()
    {
        var caracteres = new char[Longueur];
        for (var i = 0; i < Longueur; i++)
            caracteres[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return new string(caracteres);
    }
}
