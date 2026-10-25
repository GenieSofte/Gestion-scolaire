namespace GenieSoft.Domain.Common;

/// <summary>Valeurs de <see cref="Entities.JournalAudit.Action"/>.</summary>
public static class ActionsAudit
{
    public const string Creation = "creation";
    public const string Annulation = "annulation";
    public const string Modification = "modification";
    public const string Archivage = "archivage";
    public const string Restauration = "restauration";
    public const string ChangementMotDePasse = "changement_mot_de_passe";
    public const string ReinitialisationMotDePasse = "reinitialisation_mot_de_passe";

    /// <summary>Codes de secours d'un administrateur (mot de passe oublié, lot 2) : nouvelle série, puis usage d'un code pour reprendre son compte.</summary>
    public const string GenerationCodesSecours = "generation_codes_secours";
    public const string RecuperationCodeSecours = "recuperation_code_secours";

    /// <summary>Récupération assistée (lot 4) : le support GénieSchool a réinitialisé le mot de passe d'un administrateur, après vérification
    /// de son identité. Motif et opérateur dans NouvellesValeurs.</summary>
    public const string ReinitialisationParSupport = "reinitialisation_par_support";

    /// <summary>L'utilisateur a accepté une version des conditions d'utilisation (écran affiché à la connexion). Version dans NouvellesValeurs.</summary>
    public const string AcceptationConditions = "acceptation_conditions";

    /// <summary>Gestion des comptes (RAPPORT.md §102, lot 1A) : jusqu'ici seul le serveur les traçait, jamais le poste hors ligne.</summary>
    public const string ActivationCompte = "activation_compte";
    public const string DesactivationCompte = "desactivation_compte";
    public const string ChangementRole = "changement_role";

    /// <summary>Décisions DÉFINITIVES de l'onglet Paramètres &gt; Identité (RAPPORT.md §93) : chacune est irréversible.</summary>
    public const string ActivationCycle = "activation_cycle";
    public const string ActivationTypeEnseignement = "activation_type_enseignement";
    public const string DefinitionNumeroAgrement = "definition_numero_agrement";

    /// <summary>Circuit d'une évaluation (RAPPORT.md §110) : l'enseignant la soumet, la direction la valide (ses notes sont alors figées).</summary>
    public const string Soumission = "soumission";
    public const string Validation = "validation";

    /// <summary>Étapes du stepper d'une session d'examen (PLAN/RECOMMANDATIONS.md, Point 12.4) : transmission de la liste de candidats, convocation, puis résultat individuel de chaque candidat.</summary>
    public const string Transmission = "transmission";
    public const string Convocation = "convocation";
    public const string EnregistrementResultat = "enregistrement_resultat";

    /// <summary>Candidats ajoutés à une session d'examen après sa création, tant qu'elle
    /// n'est pas encore transmise (PLAN/RECOMMANDATIONS.md, Points 12.2 et 12.3) — que ce soit
    /// via l'ajout manuel d'une classe ou la détection automatique de nouvelles inscriptions
    /// (distingués dans NouvellesValeurs, pas par une constante séparée).</summary>
    public const string AjoutCandidats = "ajout_candidats";
}
