namespace GenieSoft.Domain.Common;

/// <summary>Valeurs de <see cref="Entities.JournalAudit.Module"/> — reprennent les
/// noms des modules de permissions (voir la conception de la synchro
/// serveur, section 7 Journal d'audit).</summary>
public static class ModulesAudit
{
    public const string Paiement = "paiement";
    public const string Recu = "recu";
    public const string Depense = "depense";
    public const string Utilisateur = "utilisateur";
    public const string Etablissement = "etablissement";

    /// <summary>Paramètres &gt; Académique : années, périodes, niveaux, types d'évaluation, statuts, réglages (RAPPORT.md §96).</summary>
    public const string Academique = "academique";

    /// <summary>Paramètres &gt; Frais de scolarité : types de frais, périodes et tarifs par niveau (RAPPORT.md §100).</summary>
    public const string Frais = "frais";
}
