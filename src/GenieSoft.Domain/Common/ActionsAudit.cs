namespace GenieSoft.Domain.Common;

/// <summary>Valeurs de <see cref="Entities.JournalAudit.Action"/>.</summary>
public static class ActionsAudit
{
    public const string Creation = "creation";
    public const string Annulation = "annulation";
    public const string Modification = "modification";
    public const string Archivage = "archivage";
    public const string ChangementMotDePasse = "changement_mot_de_passe";
    public const string ReinitialisationMotDePasse = "reinitialisation_mot_de_passe";

    /// <summary>Décisions DÉFINITIVES de l'onglet Paramètres &gt; Identité (RAPPORT.md §93) : chacune est irréversible.</summary>
    public const string ActivationCycle = "activation_cycle";
    public const string ActivationTypeEnseignement = "activation_type_enseignement";
    public const string DefinitionNumeroAgrement = "definition_numero_agrement";
}
