using System.Security.Cryptography;
using System.Text;

namespace GenieSoft.Domain.Common;

/// <summary>
/// Code de contrôle de la carte scolaire (RAPPORT.md §127.7, lot 6) : HMAC-SHA256 du numéro de carte par la clé secrète de l'école
/// (<c>Etablissement.CleVerificationCarte</c>), réduit à 8 caractères d'un alphabet sans ambiguïté à la lecture (ni 0/O ni 1/I). Celui qui fabrique une
/// carte sans connaître la clé ne peut pas produire un code qui passe. Le QR ne porte que le numéro et le code : aucune donnée personnelle.
///
/// Contenu du QR : <c>GSC1</c>, le numéro encodé en base 32 (même alphabet), puis le code — uniquement des majuscules et des chiffres. Une douchette
/// USB se fait passer pour un clavier : un « · » ou un « | » y seraient tapés de travers (claviers AZERTY), des lettres et chiffres non.
/// </summary>
public static class CodeVerificationCarte
{
    public const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Prefixe = "GSC1";
    private const int Longueur = 8;

    /// <summary>Alphabet du code court des cartes et du code d'école (RAPPORT.md §231) : 31 signes, sans 0, O, 1, I ni L, qui se confondent à la
    /// lecture. Les cartes d'avant gardent leur code de contrôle dans <see cref="Alphabet"/>.</summary>
    public const string AlphabetCode = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    public const int LongueurCode = Longueur;
    public const int LongueurCodeEcole = 4;

    private const string Hote = "VERIFICATION.GENIESOFTE.COM/C/";

    /// <summary>Le début du lien imprimé dans le QR, en majuscules exprès : le QR reste en mode alphanumérique, plus simple à lire.</summary>
    public const string AdresseVerification = "HTTPS://" + Hote;

    /// <summary>Une nouvelle clé : 32 octets aléatoires, en hexadécimal minuscule.</summary>
    public static string NouvelleCle() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    /// <summary>Un code tiré au hasard dans <see cref="AlphabetCode"/> : 8 signes pour une carte, 4 pour une école.</summary>
    public static string NouveauCode(int longueur = Longueur)
    {
        var code = new char[longueur];
        for (var i = 0; i < longueur; i++) code[i] = AlphabetCode[RandomNumberGenerator.GetInt32(AlphabetCode.Length)];
        return new string(code);
    }

    /// <summary>Le code court d'une nouvelle carte (§231), tiré de la clé secrète de l'école : imprévisible sans elle, et connu avant l'émission,
    /// si bien que l'aperçu montre le code qui sera imprimé. Le rang change à chaque remplacement : la nouvelle carte a un nouveau code.</summary>
    public static string CodeCarte(string cle, Guid eleveId, Guid anneeScolaireId, int rang)
    {
        var hmac = HMACSHA256.HashData(Convert.FromHexString(cle), Encoding.UTF8.GetBytes($"carte|{eleveId:N}|{anneeScolaireId:N}|{rang}"));
        var nombre = new System.Numerics.BigInteger(hmac, isUnsigned: true); // 2^256 ≫ 31^8 : aucun biais mesurable
        var code = new char[Longueur];
        for (var i = 0; i < Longueur; i++)
        {
            code[i] = AlphabetCode[(int)(nombre % AlphabetCode.Length)];
            nombre /= AlphabetCode.Length;
        }

        return new string(code);
    }

    /// <summary>« HTTPS://VERIFICATION.GENIESOFTE.COM/C/B7Q4/K7M2QX9P » : le lien du QR, 51 caractères.</summary>
    public static string Lien(string codeEcole, string code) => $"{AdresseVerification}{codeEcole}/{code}";

    /// <summary>Lit un lien de vérification (casse, http ou https, barre finale ignorés) ; null si ce n'en est pas un.</summary>
    public static (string CodeEcole, string Code)? LireLien(string? saisie)
    {
        var texte = (saisie ?? string.Empty).Trim().TrimEnd('/').ToUpperInvariant();
        var debut = texte.IndexOf(Hote, StringComparison.Ordinal);
        if (debut < 0 || texte[..debut] is not ("HTTPS://" or "HTTP://" or "")) return null;
        var parties = texte[(debut + Hote.Length)..].Split('/');
        return parties.Length == 2 && EstCode(parties[0], LongueurCodeEcole) && EstCode(parties[1], Longueur) ? (parties[0], parties[1]) : null;
    }

    /// <summary>Le code court tapé à la main (« k7m2-qx9p », « K7M2 QX9P ») en majuscules, sans tiret ni espace ; null s'il n'a pas 8 signes de
    /// <see cref="AlphabetCode"/>.</summary>
    public static string? LireCode(string? saisie)
    {
        var code = Normaliser(saisie ?? string.Empty);
        return EstCode(code, Longueur) ? code : null;
    }

    public static bool EstCode(string code, int longueur) => code.Length == longueur && code.All(c => AlphabetCode.Contains(c));

    /// <summary>La place (à partir de 1) du premier signe qui n'existe pas dans un code (0, O, 1, I, L…) ; 0 s'il n'y en a pas.</summary>
    public static int PremierSigneInterdit(string? saisie)
    {
        var code = Normaliser(saisie ?? string.Empty);
        for (var i = 0; i < code.Length; i++)
            if (!AlphabetCode.Contains(code[i])) return i + 1;
        return 0;
    }

    public static string Calculer(string cle, string numero)
    {
        var hmac = HMACSHA256.HashData(Convert.FromHexString(cle), Encoding.UTF8.GetBytes(numero.Trim()));
        var code = new char[Longueur];
        for (var i = 0; i < Longueur; i++) code[i] = Alphabet[hmac[i] % Alphabet.Length]; // 256 = 8 × 32 : aucun biais
        return new string(code);
    }

    public static string ContenuQr(string cle, string numero) => $"{Prefixe}{EncoderBase32(Encoding.UTF8.GetBytes(numero.Trim()))}{Calculer(cle, numero)}";

    /// <summary>« ABCD-EFGH », tel qu'imprimé sous le QR.</summary>
    public static string Afficher(string code) => $"{code[..4]}-{code[4..]}";

    /// <summary>Lit ce que la douchette a tapé (le contenu du QR) ; null si ce n'est pas le QR d'une carte GenieSoft.</summary>
    public static (string Numero, string Code)? LireQr(string? saisie)
    {
        var texte = Normaliser(saisie ?? string.Empty);
        if (texte.Length <= Prefixe.Length + Longueur || !texte.StartsWith(Prefixe, StringComparison.Ordinal)) return null;
        var numero = DecoderBase32(texte[Prefixe.Length..^Longueur]);
        if (numero is null) return null;
        try
        {
            var texteNumero = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(numero).Trim();
            return texteNumero.Length == 0 ? null : (texteNumero, texte[^Longueur..]);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    /// <summary>Le numéro tel qu'on peut le taper à la main : sans espaces ni séparateurs (« · », « . », « - »), en majuscules — « CSB-0142-26-1 »,
    /// « CSB-0142 · 26 · 1 » (cartes d'avant le §208) et « csb0142261 » désignent la même carte. Le code de contrôle départage toujours.</summary>
    public static string NormaliserNumero(string numero) =>
        new(numero.Where(c => !char.IsWhiteSpace(c) && c is not '·' and not '.' and not '•' and not '-').Select(char.ToUpperInvariant).ToArray());

    private static string EncoderBase32(byte[] octets)
    {
        var resultat = new StringBuilder();
        int tampon = 0, bits = 0;
        foreach (var octet in octets)
        {
            tampon = (tampon << 8) | octet;
            bits += 8;
            while (bits >= 5)
            {
                resultat.Append(Alphabet[(tampon >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }

        if (bits > 0) resultat.Append(Alphabet[(tampon << (5 - bits)) & 31]);
        return resultat.ToString();
    }

    private static byte[]? DecoderBase32(string texte)
    {
        var octets = new List<byte>();
        int tampon = 0, bits = 0;
        foreach (var c in texte)
        {
            var valeur = Alphabet.IndexOf(c);
            if (valeur < 0) return null;
            tampon = (tampon << 5) | valeur;
            bits += 5;
            if (bits >= 8)
            {
                octets.Add((byte)((tampon >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }

        return octets.ToArray();
    }

    /// <summary>Le code saisi (casse, espaces, tiret ignorés) correspond-il au numéro ? Comparaison en temps constant.</summary>
    public static bool Verifier(string cle, string numero, string codeSaisi) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Calculer(cle, numero)), Encoding.ASCII.GetBytes(Normaliser(codeSaisi)));

    public static string Normaliser(string code) =>
        new(code.Where(c => !char.IsWhiteSpace(c) && c != '-').Select(char.ToUpperInvariant).ToArray());
}
