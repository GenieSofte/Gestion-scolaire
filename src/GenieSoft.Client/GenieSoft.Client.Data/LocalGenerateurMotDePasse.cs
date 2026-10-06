using System.Security.Cryptography;
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local de GenerateurMotDePasse (Infrastructure.Security) —
/// même algorithme, pour que la création d'utilisateur hors ligne produise un
/// mot de passe temporaire tout aussi sûr que côté serveur.</summary>
public sealed class LocalGenerateurMotDePasse : IGenerateurMotDePasse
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
