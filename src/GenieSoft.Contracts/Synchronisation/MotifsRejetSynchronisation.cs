namespace GenieSoft.Contracts.Synchronisation;

/// <summary>Motifs de rejet du push que le poste reconnaît : ni l'un ni l'autre ne dit que la donnée est fausse, ils ne doivent donc pas
/// la mettre en quarantaine (2026-10-27). Le serveur les écrit, le poste les lit : un serveur plus ancien renvoie déjà ces mêmes textes.</summary>
public static class MotifsRejetSynchronisation
{
    /// <summary>Le serveur ne connaît pas encore la table : il est plus ancien que le poste (pas encore redéployé). La ligne attend.</summary>
    public static string TableNonSupportee(string nomTable) => $"{DebutTableNonSupportee}{nomTable}' non supportée.";

    public const string DebutTableNonSupportee = "Synchronisation de la table '";

    /// <summary>Acceptation des conditions poussée avec le jeton d'une autre personne : elle attend que son titulaire se connecte en ligne.</summary>
    public const string AcceptationDUnAutreUtilisateur = "Chacun ne peut enregistrer que sa propre acceptation des conditions d'utilisation.";

    /// <summary>Travail 7d : la base du serveur n'a pas encore la colonne ou la table de cette saisie (mise à jour pas encore appliquée).
    /// La donnée n'y est pour rien : la ligne attend au lieu de partir en quarantaine (306 saisies bloquées ainsi le 2026-12-02).</summary>
    public const string ServeurPasAJour = "Le serveur n'est pas encore à jour pour cette saisie : elle attend sa mise à jour, rien n'est perdu.";

    /// <summary>Vrai si le rejet tient au serveur ou au jeton, pas à la donnée : la ligne reste en file au lieu de partir en quarantaine.</summary>
    public static bool EstTemporaire(string? motif) =>
        motif is not null
        && ((motif.StartsWith(DebutTableNonSupportee, StringComparison.Ordinal) && motif.EndsWith("' non supportée.", StringComparison.Ordinal))
            || motif == AcceptationDUnAutreUtilisateur
            || motif == ServeurPasAJour);
}
