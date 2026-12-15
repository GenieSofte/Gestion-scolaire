namespace GenieSoft.Client.Services;

/// <summary>Codes de permission (« module.action ») que le CLIENT contrôle lui-même avant d'agir —
/// jusqu'ici aucun écran ne lisait <see cref="SessionUtilisateur.Permissions"/> (RAPPORT.md §93, S2) :
/// seul le serveur refusait, et seulement quand la modification lui parvenait. Mêmes codes que ceux
/// posés par <c>[RequierPermission]</c> côté Api, attribués au seul rôle Administrateur à ce jour.</summary>
public static class CodesPermission
{
    public const string EtablissementModifier = "etablissement.modifier";
    public const string EtablissementCycleCreer = "etablissement_cycle.creer";
    public const string EtablissementTypeEnseignementCreer = "etablissement_type_enseignement.creer";

    // Paramètres > Académique (RAPPORT.md §96, Phase 1) : mêmes codes que les [RequierPermission] des contrôleurs, contrôlés AUSSI sur
    // le poste (hors ligne, rien d'autre ne refusait avant la synchro). Aucune permission « modifier / archiver » n'existe pour
    // les statuts ni pour les types de filière : seule la création y est possible.
    public const string AnneeScolaireCreer = "annee_scolaire.creer";
    public const string AnneeScolaireModifier = "annee_scolaire.modifier";
    public const string AnneeScolaireArchiver = "annee_scolaire.archiver";
    public const string PeriodeNotationCreer = "periode_notation.creer";
    public const string PeriodeNotationModifier = "periode_notation.modifier";
    public const string PeriodeNotationArchiver = "periode_notation.archiver";
    public const string NiveauClasseCreer = "niveau_classe.creer";
    public const string NiveauClasseModifier = "niveau_classe.modifier";
    public const string NiveauClasseArchiver = "niveau_classe.archiver";
    public const string TypeEvaluationCreer = "type_evaluation.creer";
    public const string TypeEvaluationModifier = "type_evaluation.modifier";
    public const string TypeEvaluationArchiver = "type_evaluation.archiver";
    public const string StatutEleveCreer = "statut_eleve.creer";
    public const string StatutEnseignantCreer = "statut_enseignant.creer";
    public const string FiliereCreer = "filiere.creer";
    public const string FiliereModifier = "filiere.modifier";
    public const string FiliereArchiver = "filiere.archiver";
    public const string TypeFiliereCreer = "type_filiere.creer";

    // Paramètres > Frais de scolarité (RAPPORT.md §100, Phase 1) : mêmes codes que les [RequierPermission] de TypesFraisController,
    // PeriodesFraisController et GrillesTarifairesController. Aucune permission « modifier » n'existe pour un type de frais ni pour une période
    // (la migration qui l'ajouterait relève de la Phase 2) : renommer exige donc le droit de CRÉER, et restaurer le droit d'ARCHIVER.
    public const string TypeFraisCreer = "type_frais.creer";
    public const string TypeFraisArchiver = "type_frais.archiver";
    public const string PeriodeFraisCreer = "periode_frais.creer";
    public const string PeriodeFraisArchiver = "periode_frais.archiver";
    public const string GrilleTarifaireCreer = "grille_tarifaire.creer";
    public const string GrilleTarifaireModifier = "grille_tarifaire.modifier";
    public const string GrilleTarifaireArchiver = "grille_tarifaire.archiver";

    // Paramètres > Compte et sécurité (RAPPORT.md §102) : mêmes codes que les [RequierPermission] de JournalAuditController et AppareilsController.
    // Tenus, par défaut, par le seul rôle Administrateur ; le service local ne les contrôlait pas, le serveur seul les aurait refusés.
    public const string JournalAuditConsulter = "journal_audit.consulter";
    public const string AppareilConsulter = "appareil.consulter";

    // Masquage d'écrans sensibles par rôle (2026-10-17, sous-projet 1) : mêmes codes que les permissions "Consulter" déjà seedées côté serveur (PermissionConfiguration.cs), jamais
    // vérifiées jusqu'ici côté client. Pilotent la visibilité du menu ET des ViewModels.
    public const string EtablissementConsulter = "etablissement.consulter";
    public const string UtilisateurConsulter = "utilisateur.consulter";

    /// <summary>Gestion des comptes (réinitialiser un mot de passe, rôle…) : réservée aux administrateurs. Porte aussi les codes de secours du compte connecté
    /// (mot de passe oublié, lot 2) — même permission que côté serveur (UtilisateursController).</summary>
    public const string UtilisateurModifier = "utilisateur.modifier";

    /// <summary>Désactiver ou réactiver un compte (UtilisateursController.ChangerStatut).</summary>
    public const string UtilisateurDesactiver = "utilisateur.desactiver";
    public const string AnneeScolaireConsulter = "annee_scolaire.consulter";
    public const string PeriodeNotationConsulter = "periode_notation.consulter";
    public const string TypeFraisConsulter = "type_frais.consulter";
    public const string PeriodeFraisConsulter = "periode_frais.consulter";
    public const string GrilleTarifaireConsulter = "grille_tarifaire.consulter";
    public const string PaiementConsulter = "paiement.consulter";
    public const string DepenseConsulter = "depense.consulter";
    public const string EcheancierConsulter = "echeancier.consulter";
    public const string NoteConsulter = "note.consulter";
    public const string CreneauEdtConsulter = "creneau_edt.consulter";
    public const string AffectationEnseignantConsulter = "affectation_enseignant.consulter";
    public const string PresenceConsulter = "presence.consulter";
    public const string TuteurConsulter = "tuteur.consulter";
    public const string DocumentEleveConsulter = "document_eleve.consulter";
    public const string DocumentEleveCreer = "document_eleve.creer";
    public const string TypeDocumentConsulter = "type_document.consulter";
    public const string TypeDocumentCreer = "type_document.creer";

    // Fiche Élève (RAPPORT.md §106) : mêmes codes que les [RequierPermission] d'ElevesController, TuteursController, ElevesTuteursController,
    // PaiementsController, EcheanciersController et PresencesController. La CONSULTATION de la fiche (identité, notes, présences, finances,
    // documents) reste ouverte à tout utilisateur connecté, quel que soit son rôle (décision de l'utilisateur, 2026-10-15) : seules les ACTIONS sont gardées.
    // Création d'un élève, d'un enseignant, appel (synchronisation fermée par défaut, 2026-10-28) : le serveur exige ces droits à la poussée.
    public const string EleveCreer = "eleve.creer";
    public const string EleveModifier = "eleve.modifier";
    public const string EleveChangerStatut = "eleve.changer_statut";
    public const string TuteurCreer = "tuteur.creer";
    public const string EleveTuteurCreer = "eleve_tuteur.creer";
    public const string PaiementCreer = "paiement.creer";
    public const string RecuAnnuler = "recu.annuler";
    public const string EcheancierCreer = "echeancier.creer";
    public const string PresenceCreer = "presence.creer";
    public const string PresenceModifier = "presence.modifier";
    public const string PresenceJustifier = "presence.justifier";
    /// <summary>Créer un compte de connexion (dont l'accès d'un enseignant, RAPPORT.md §143).</summary>
    public const string UtilisateurCreer = "utilisateur.creer";
    /// <summary>Justifier une absence après le délai des règles académiques (RAPPORT.md §138) : direction seulement.</summary>
    public const string PresenceJustifierHorsDelai = "presence.justifier_hors_delai";

    // Fiche Enseignant (RAPPORT.md §108) : mêmes codes que les [RequierPermission] d'EnseignantsController et de DocumentsEnseignantController. La consultation de la fiche reste ouverte à
    // tout utilisateur connecté ; seules les ACTIONS sont gardées, ainsi que le TÉLÉCHARGEMENT du contenu d'un document (un contrat de travail peut mentionner un salaire).
    public const string EnseignantCreer = "enseignant.creer";
    public const string EnseignantModifier = "enseignant.modifier";
    public const string EnseignantDesactiver = "enseignant.desactiver";
    public const string DocumentEnseignantConsulter = "document_enseignant.consulter";
    public const string DocumentEnseignantCreer = "document_enseignant.creer";

    // Notes & bulletins (RAPPORT.md §110) : mêmes codes que les [RequierPermission] de NotesController, EvaluationsController, SynthesesPeriodeController et BulletinsController. Le rôle Enseignant
    // détient la saisie, la création, la modification et la SOUMISSION d'une évaluation mais pas sa VALIDATION ni la génération des bulletins (réservées à la direction) : « Verrouiller » ne
    // doit donc jamais demander à un enseignant une étape qu'il n'a pas le droit de faire. La consultation de l'écran reste ouverte à tout utilisateur connecté ; seules les ACTIONS sont gardées.
    public const string NoteCreer = "note.creer";
    public const string NoteModifier = "note.modifier";
    public const string EvaluationCreer = "evaluation.creer";
    public const string EvaluationModifier = "evaluation.modifier";
    public const string EvaluationSoumettre = "evaluation.soumettre";
    public const string EvaluationValider = "evaluation.valider";
    public const string SynthesePeriodeGenerer = "synthese_periode.generer";
    public const string BulletinGenerer = "bulletin.generer";

    // Modèles de bulletin (RAPPORT.md §119) : mêmes codes que les [RequierPermission] de GabaritsBulletinController ; « creer » couvre toute la gestion
    // des modèles de l'école (dupliquer, modifier, modèle par défaut, retirer, affecter à un niveau).
    public const string GabaritBulletinConsulter = "gabarit_bulletin.consulter";
    public const string GabaritBulletinCreer = "gabarit_bulletin.creer";
    public const string BulletinPublier = "bulletin.publier";

    // Échéanciers (Finances) : même code que [RequierPermission("echeancier.modifier")] sur EcheanciersController.
    // EcheancierCreer existe déjà plus haut.
    public const string EcheancierModifier = "echeancier.modifier";

    // Finances, Travail 1b : mêmes codes que la synchronisation (DroitsPoussee) revérifie.
    public const string FraisReduire = "frais.reduire";
    public const string FraisAnnuler = "frais.annuler";
    public const string FraisRembourser = "frais.rembourser";
    public const string FraisParametrer = GenieSoft.Domain.Regles.DroitsFrais.Parametrer;

    // Dépenses : mêmes codes que les [RequierPermission] de DepensesController.
    public const string DepenseCreer = "depense.creer";
    public const string DepenseAnnuler = "depense.annuler";

    // Catégories de dépense : mêmes codes que les [RequierPermission] de CategoriesDepenseController.
    public const string CategorieDepenseCreer = "categorie_depense.creer";
    public const string CategorieDepenseArchiver = "categorie_depense.archiver";

    // Modes de paiement : mêmes codes que les [RequierPermission] de ModesPaiementController.
    public const string ModePaiementCreer = "mode_paiement.creer";
    public const string ModePaiementArchiver = "mode_paiement.archiver";

    // Classes : mêmes codes que les [RequierPermission] de ClassesController. ClasseArchiver
    // (ajoutée le 2026-10-19, Point 7.5 de l'audit) sert aux DEUX actions Archiver ET Réactiver —
    // aucune permission "classe.reactiver" séparée (même convention que ReactiverEtablissement).
    public const string ClasseCreer = "classe.creer";
    public const string ClasseModifier = "classe.modifier";
    public const string ClasseArchiver = "classe.archiver";

    // Matières : mêmes codes que les [RequierPermission] de MatieresController.
    public const string MatiereCreer = "matiere.creer";
    public const string MatiereModifier = "matiere.modifier";
    public const string MatiereArchiver = "matiere.archiver";

    // Stages : mêmes codes que les [RequierPermission] de StagesController.
    public const string StageCreer = "stage.creer";
    public const string StageModifier = "stage.modifier";
    public const string StageArchiver = "stage.archiver";

    // Emploi du temps : mêmes codes que les [RequierPermission] de CreneauxEdtController.
    // CreneauEdtArchiver n'était jusqu'au 2026-10-19 accordée à AUCUN rôle (permission jamais
    // seedée malgré le contrôleur qui l'exige — voir migration AjoutPermissionArchiverCreneauEdt).
    public const string CreneauEdtCreer = "creneau_edt.creer";
    public const string CreneauEdtModifier = "creneau_edt.modifier";
    public const string CreneauEdtArchiver = "creneau_edt.archiver";

    // Coefficients matière, affectations enseignant, documents générés, inscriptions : mêmes codes
    // que les [RequierPermission] des contrôleurs correspondants.
    public const string CoefficientMatiereCreer = "coefficient_matiere.creer";
    public const string AffectationEnseignantCreer = "affectation_enseignant.creer";
    public const string DocumentGenereCreer = "document_genere.creer";
    public const string DocumentGenereSupprimer = "document_genere.supprimer";

    /// <summary>Carte scolaire (RAPPORT.md §127.6-E) : établir, exporter et imprimer la carte d'un élève.</summary>
    public const string CarteScolaireEmettre = "carte_scolaire.emettre";

    /// <summary>Carte scolaire : remplacer une carte (motif obligatoire) ou la déclarer perdue.</summary>
    public const string CarteScolaireRemplacer = "carte_scolaire.remplacer";
    /// <summary>Signature et cachet de l'établissement (RAPPORT.md §127.5, lot 4) : déposer, remplacer, retirer — direction seulement.</summary>
    public const string EtablissementSignatureGerer = "etablissement.signature_gerer";
    public const string InscriptionCreer = "inscription.creer";

    /// <summary>Changer un élève de classe en cours d'année (RAPPORT.md §223) : motif obligatoire, noté au journal.</summary>
    public const string InscriptionChangerClasse = "inscription.changer_classe";

    // Sessions d'examen : mêmes codes que les [RequierPermission] de SessionsExamenController.
    public const string SessionExamenCreer = "session_examen.creer";
    public const string SessionExamenTransmettre = "session_examen.transmettre";
    public const string SessionExamenConvoquer = "session_examen.convoquer";
    public const string CandidatExamenEnregistrerResultat = "candidat_examen.enregistrer_resultat";
}
