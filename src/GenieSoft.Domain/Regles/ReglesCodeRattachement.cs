using System.Security.Cryptography;
using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Regles;

/// <summary>
/// Code de rattachement d'un poste à son école (2026-10-28) : affiché sur la fiche de l'école dans le tableau de bord GénieSoft, saisi au
/// premier lancement d'un poste neuf. Il ne fait qu'aiguiller le poste vers son école — se connecter exige toujours un compte. 8 caractères du
/// même alphabet que le code des cartes (ni 0/O ni 1/I), pour être dicté au téléphone sans erreur : environ mille milliards de codes,
/// hors de portée d'un essai au hasard avec la limite de débit de l'Api.
/// </summary>
public static class ReglesCodeRattachement
{
    public const int Longueur = 8;

    public static string Nouveau()
    {
        var code = new char[Longueur];
        for (var i = 0; i < Longueur; i++) code[i] = CodeVerificationCarte.Alphabet[RandomNumberGenerator.GetInt32(CodeVerificationCarte.Alphabet.Length)];
        return new string(code);
    }

    /// <summary>« K7PM-4XQ2 », tel qu'affiché et dicté.</summary>
    public static string Afficher(string code) => code.Length == Longueur ? $"{code[..4]}-{code[4..]}" : code;

    /// <summary>La saisie sans espaces ni tiret, en majuscules : « k7pm 4xq2 » et « K7PM-4XQ2 » désignent le même code.</summary>
    public static string Normaliser(string? saisie) =>
        new((saisie ?? string.Empty).Where(c => !char.IsWhiteSpace(c) && c != '-').Select(char.ToUpperInvariant).ToArray());

    /// <summary>Vrai si le code normalisé a la bonne forme (longueur, alphabet) — sans dire s'il existe.</summary>
    public static bool EstBienForme(string codeNormalise) =>
        codeNormalise.Length == Longueur && codeNormalise.All(c => CodeVerificationCarte.Alphabet.Contains(c));
}
