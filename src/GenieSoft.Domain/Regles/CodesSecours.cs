using System.Security.Cryptography;
using System.Text;

namespace GenieSoft.Domain.Regles;

/// <summary>Codes de secours d'un administrateur : 10 codes à usage unique, montrés une seule fois, qui permettent de choisir un nouveau
/// mot de passe sans en connaître l'ancien. Seule une empreinte SHA-256 est conservée — suffisante ici, contrairement à un mot de passe,
/// parce qu'un code est tiré au hasard (12 caractères sur 32 possibles, 60 bits) : impossible à deviner, inutile de ralentir le hachage.
/// L'identifiant du compte entre dans l'empreinte : un même code ne donne jamais la même empreinte sur deux comptes.</summary>
public static class CodesSecours
{
    public const int NombreParSerie = 10;

    public const int Longueur = 12;

    /// <summary>Ni 0/O ni 1/I : le code est recopié à la main depuis une feuille imprimée.</summary>
    public const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>Majuscules, sans espaces ni tirets (y compris les tirets longs d'un traitement de texte).</summary>
    public static string Normaliser(string? saisie) =>
        new((saisie ?? string.Empty).Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    /// <summary>« K7F39QMX2RTA » → « K7F3-9QMX-2RTA » : trois groupes de quatre, plus faciles à relire et à recopier.</summary>
    public static string Formater(string codeBrut)
    {
        var code = Normaliser(codeBrut);
        return string.Join('-', Enumerable.Range(0, (code.Length + 3) / 4).Select(i => code.Substring(i * 4, Math.Min(4, code.Length - (i * 4)))));
    }

    public static string Empreinte(Guid utilisateurId, string code)
    {
        var octets = SHA256.HashData(Encoding.UTF8.GetBytes($"{utilisateurId:N}:{Normaliser(code)}"));
        return Convert.ToHexString(octets);
    }

    /// <summary>Comparaison en temps constant : la durée ne révèle pas combien de caractères concordent.</summary>
    public static bool EmpreintesEgales(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));
}
