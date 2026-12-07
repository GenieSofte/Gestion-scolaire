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

    /// <summary>AUDIT Z5 : connexions au serveur. Un échec sur un compte verrouillé a sa propre action, pour repérer une attaque en cours.</summary>
    public const string Connexion = "connexion";
    public const string EchecConnexion = "echec_connexion";
    public const string TentativeCompteVerrouille = "tentative_compte_verrouille";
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
    public const string TransmissionAdministrationPrincipale = "transmission_administration_principale";

    /// <summary>Décisions DÉFINITIVES de l'onglet Paramètres &gt; Identité (RAPPORT.md §93) : chacune est irréversible.</summary>
    public const string ActivationCycle = "activation_cycle";
    public const string ActivationTypeEnseignement = "activation_type_enseignement";
    public const string DefinitionNumeroAgrement = "definition_numero_agrement";

    /// <summary>Circuit d'une évaluation (RAPPORT.md §110) : l'enseignant la soumet, la direction la valide (ses notes sont alors figées).</summary>
    public const string Soumission = "soumission";
    public const string Validation = "validation";

    /// <summary>Évaluation verrouillée rouverte pour correction, mot de passe retapé (RAPPORT.md §162) ; et chaque mot de passe refusé à cette occasion.</summary>
    public const string Reouverture = "reouverture";
    public const string ReouvertureRefusee = "reouverture_refusee";

    /// <summary>Étapes du stepper d'une session d'examen (PLAN/RECOMMANDATIONS.md, Point 12.4) : transmission de la liste de candidats, convocation, puis résultat individuel de chaque candidat.</summary>
    public const string Transmission = "transmission";
    public const string Convocation = "convocation";
    public const string EnregistrementResultat = "enregistrement_resultat";

    /// <summary>Candidats ajoutés à une session d'examen après sa création, tant qu'elle
    /// n'est pas encore transmise (PLAN/RECOMMANDATIONS.md, Points 12.2 et 12.3) — que ce soit
    /// via l'ajout manuel d'une classe ou la détection automatique de nouvelles inscriptions
    /// (distingués dans NouvellesValeurs, pas par une constante séparée).</summary>
    public const string AjoutCandidats = "ajout_candidats";

    /// <summary>Une carte scolaire imprimée ou exportée à nouveau, sous le même numéro (RAPPORT.md §127.6-C) : l'émission et le remplacement sont
    /// gardés par la carte elle-même, la réimpression seulement par ce journal.</summary>
    public const string Reimpression = "reimpression";

    /// <summary>Export d'une liste nominative (élèves) en PDF ou Excel : des données personnelles sortent du logiciel (RAPPORT.md §160).</summary>
    public const string Export = "export";

    /// <summary>Signature ou cachet de l'établissement (RAPPORT.md §127.5, lot 4) : déposé, remplacé, retiré. Le journal garde le type et l'empreinte,
    /// jamais l'image.</summary>
    public const string DepotVisuelOfficiel = "depot_visuel_officiel";
    public const string RemplacementVisuelOfficiel = "remplacement_visuel_officiel";
    public const string RetraitVisuelOfficiel = "retrait_visuel_officiel";

    /// <summary>Un administrateur a inscrit un élève dans une classe déjà complète (RAPPORT.md §136). Classe, effectif et capacité dans NouvellesValeurs.</summary>
    public const string DepassementCapacite = "depassement_capacite";

    /// <summary>Une absence justifiée après le délai de Paramètres › Académique › Règles (RAPPORT.md §138), par un utilisateur autorisé.</summary>
    public const string JustificationHorsDelai = "justification_hors_delai";

    /// <summary>Frais obligatoires appliqués d'office (Finances, Travail 2a) : à l'inscription ou après l'ajout d'un tarif. Une entrée par lot,
    /// avec le nombre d'élèves, le total et la liste des élèves concernés.</summary>
    public const string FacturationAutomatique = "facturation_automatique";

    /// <summary>Un reçu imprimé ou exporté (Finances, Travail 5d) : la première fois l'original, ensuite « DUPLICATA n° k ». Le nombre d'entrées
    /// fait le numéro du duplicata ; un second original ne peut donc pas servir à réclamer deux fois.</summary>
    public const string ImpressionRecu = "impression_recu";

    /// <summary>Saisies en quarantaine remises dans la file d'envoi par un administrateur (Travail 7c), une entrée par geste.</summary>
    public const string RenvoiQuarantaine = "renvoi_quarantaine";

    /// <summary>Bulletins générés alors que la classe n'était pas complète (Travail 22b) : l'utilisateur a choisi « Générer quand même ». Classe, période et ce qui manquait dans NouvellesValeurs.</summary>
    public const string GenerationBulletinsIncomplete = "generation_bulletins_incomplete";
}
