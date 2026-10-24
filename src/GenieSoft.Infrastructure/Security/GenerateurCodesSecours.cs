using System.Security.Cryptography;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Infrastructure.Security;

/// <summary>Tire les codes de secours avec <see cref="RandomNumberGenerator"/> (jamais <see cref="Random"/>), dans l'alphabet sans
/// caractères ambigus de <see cref="CodesSecours.Alphabet"/>.</summary>
public sealed class GenerateurCodesSecours : IGenerateurCodesSecours
{
    public IReadOnlyList<string> Generer(int nombre)
    {
        var codes = new HashSet<string>();
        while (codes.Count < nombre)
        {
            var caracteres = new char[CodesSecours.Longueur];
            for (var i = 0; i < caracteres.Length; i++)
                caracteres[i] = CodesSecours.Alphabet[RandomNumberGenerator.GetInt32(CodesSecours.Alphabet.Length)];
            codes.Add(new string(caracteres));
        }

        return codes.ToList();
    }
}
