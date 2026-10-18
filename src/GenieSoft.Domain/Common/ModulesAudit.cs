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

    /// <summary>Dossier de l'élève : archivage, réactivation et modification d'identité (RAPPORT.md §106).</summary>
    public const string Eleve = "eleve";

    /// <summary>Dossier de l'enseignant : archivage, réactivation et modification (RAPPORT.md §108).</summary>
    public const string Enseignant = "enseignant";

    /// <summary>Notes et évaluations : création, soumission et validation d'une évaluation (RAPPORT.md §110). Les notes elles-mêmes ont leur propre journal (<see cref="Entities.JournalAuditNotes"/>).</summary>
    public const string Notes = "notes";
}
