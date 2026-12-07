using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace GenieSoft.Client.ViewModels.ImportNotes;

/// <summary>Ce que la feuille cachée « GenieSchool » garantit : l'école, la classe, la période, les évaluations de chaque matière (dans l'ordre des
/// colonnes) et les élèves du modèle. Signé par HMAC-SHA256 avec une clé dérivée de la clé secrète de l'école (<c>CleVerificationCarte</c>, créée par
/// le serveur, synchronisée sur chaque poste, jamais dans le code) : un fichier bricolé ou venant d'une autre école est refusé.</summary>
public sealed record EnteteImportNotes(
    Guid EtablissementId, Guid ClasseId, string Classe, Guid PeriodeId, string Periode,
    IReadOnlyList<(string Feuille, Guid MatiereId, IReadOnlyList<Guid> Evaluations)> Feuilles, IReadOnlyList<Guid> Eleves)
{
    public string Canonique() =>
        $"v1|{EtablissementId:N}|{ClasseId:N}|{PeriodeId:N}"
        + string.Concat(Feuilles.Select(f => $"|m:{f.Feuille}:{f.MatiereId:N}:{string.Join(',', f.Evaluations.Select(e => e.ToString("N")))}"))
        + "|e:" + string.Join(',', Eleves.Select(e => e.ToString("N")).Order(StringComparer.Ordinal));
}

public static class SignatureImportNotes
{
    /// <summary>Null si l'école n'a pas encore de clé sur ce poste (pas encore synchronisée).</summary>
    public static byte[]? Cle(string? cleEcole)
    {
        if (string.IsNullOrWhiteSpace(cleEcole)) return null;
        byte[] secret;
        try { secret = Convert.FromHexString(cleEcole); }
        catch (FormatException) { secret = Encoding.UTF8.GetBytes(cleEcole); }
        // Clé propre à l'import des notes : la clé des cartes ne signe jamais directement un autre usage.
        return HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes("GenieSchool/import-notes/v1"));
    }

    public static string Signer(EnteteImportNotes entete, byte[] cle) =>
        Convert.ToHexString(HMACSHA256.HashData(cle, Encoding.UTF8.GetBytes(entete.Canonique())));

    public static bool Verifier(EnteteImportNotes entete, string signature, byte[] cle)
    {
        byte[] attendue;
        try { attendue = Convert.FromHexString(signature.Trim()); }
        catch (FormatException) { return false; }
        return CryptographicOperations.FixedTimeEquals(attendue, HMACSHA256.HashData(cle, Encoding.UTF8.GetBytes(entete.Canonique())));
    }

    public const string MessageModifie = "Ce fichier a été modifié en dehors de GénieSchool : téléchargez un nouveau modèle.";
}
