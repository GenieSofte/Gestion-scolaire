using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Application.Synchronisation.Commands.PousserChangements;

/// <summary>Nature d'une décision de <see cref="DroitsPoussee"/>.</summary>
public enum NatureDecisionPoussee
{
    /// <summary>Aucun poste ne fait cette écriture : refusée, quels que soient les droits.</summary>
    Refusee,

    /// <summary>Tout compte connecté qui synchronise peut la faire.</summary>
    Ouverte,

    /// <summary>Un des <see cref="DecisionPoussee.Droits"/> suffit.</summary>
    ParDroits,
}

/// <summary>Ce qu'exige la poussée d'une écriture sur une table.</summary>
public sealed record DecisionPoussee(NatureDecisionPoussee Nature, IReadOnlyList<string> Droits);

/// <summary>
/// Droits exigés à la poussée générique (POST api/sync/push), table par table et opération par opération. Sortis de
/// PousserChangementsHandler (tour de sécurité du 2026-10-28) pour qu'un test puisse vérifier qu'aucune table n'est oubliée.
/// "Modification" regroupe toute opération qui n'est pas une création.
/// </summary>
public static class DroitsPoussee
{
    private const string Creation = "Creation";

    /// <summary>Point 3.2 de l'audit (lots 1-5, 2026-10-19) : le contrôle "synchronisation.pousser" sur
    /// SyncController est générique — un compte qui le détient (tout rôle non-admin, socle accordé le
    /// 2026-10-17) pouvait pousser n'importe quel changement sur CES tables sans jamais détenir la
    /// permission métier précise que l'endpoint REST dédié exigerait (ex. POST /api/classes exige
    /// "classe.modifier", mais rien ici ne le revérifiait). Ne couvre QUE les tables dont le chemin
    /// client *Local légitime est connu avec certitude (celles où GardeDroits.Exiger a été posé côté
    /// Client) — une table absente de ce tableau n'est PAS revalidée (comportement inchangé), pour ne
    /// jamais bloquer à tort un chemin existant non encore audité. "Modification" ici regroupe TOUTE
    /// transition qui n'est pas une Création (Modifier ET Archiver partagent la même valeur
    /// TypeOperation="Modification" dans ce protocole, qui ne distingue pas les actions fines) : la
    /// liste associée est un ensemble OR — n'importe laquelle de ces permissions suffit, jamais toutes
    /// à la fois.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> PermissionsCreationParTable = new Dictionary<string, string[]>
    {
        ["classe"] = ["classe.creer"],
        ["matiere"] = ["matiere.creer"],
        ["stage"] = ["stage.creer"],
        ["echeancier"] = ["echeancier.creer"],
        ["depense"] = ["depense.creer"],
        ["categoriedepense"] = ["categorie_depense.creer"],
        ["modepaiement"] = ["mode_paiement.creer"],
        ["creneauedt"] = ["creneau_edt.creer"],
        ["coefficientmatiere"] = ["coefficient_matiere.creer"],
        ["affectationenseignant"] = ["affectation_enseignant.creer"],
        ["documentgenere"] = ["document_genere.creer"],
        ["inscription"] = ["inscription.creer"],
        ["sessionexamen"] = ["session_examen.creer"],
        // CandidatExamen n'a pas de permission de création propre : les lignes sont créées en
        // effet de bord de CreerSessionExamenAsync, AjouterClasseAsync ou
        // AjouterCandidatsDetectesAsync (Points 12.2/12.3 de l'audit, 2026-10-19) — les trois
        // gardées par la même permission session_examen.creer (même famille d'opération :
        // constituer/étendre la liste de candidats).
        ["candidatexamen"] = ["session_examen.creer"],
        // Paiements (tour de sécurité du 2026-10-28) : ServicePaiementsLocal crée ensemble le paiement, son reçu et la synthèse financière
        // de l'élève — le droit est celui de PaiementsController.
        ["paiement"] = ["paiement.creer"],
        ["recu"] = ["paiement.creer"],
        ["synthesefinanciereeleve"] = ["paiement.creer"],

        // Point 3.2, lot 7 (2026-10-23, RAPPORT.md §125) : les tables dont le Service*Local gardait déjà son chemin côté client et que
        // les lots 1 à 6 n'avaient pas revalidées côté serveur — réaudité une à une dans le code des services (chaque création n'a
        // qu'une seule permission possible).
        ["anneescolaire"] = ["annee_scolaire.creer"],
        ["periodenotation"] = ["periode_notation.creer"],
        ["filiere"] = ["filiere.creer"],
        ["niveauclasse"] = ["niveau_classe.creer"],
        ["typeevaluation"] = ["type_evaluation.creer"],
        ["statuteleve"] = ["statut_eleve.creer"],
        ["statutenseignant"] = ["statut_enseignant.creer"],
        ["typefiliere"] = ["type_filiere.creer"],
        ["typefrais"] = ["type_frais.creer"],
        ["periodefrais"] = ["periode_frais.creer"],
        ["grilletarifaire"] = ["grille_tarifaire.creer"],
        ["tuteur"] = ["tuteur.creer"],
        ["elevetuteur"] = ["eleve_tuteur.creer"],
        ["etablissementcycleactif"] = ["etablissement_cycle.creer"],
        ["etablissementtypeenseignementactif"] = ["etablissement_type_enseignement.creer"],
        ["note"] = ["note.creer"],
        ["evaluation"] = ["evaluation.creer"],
        // Conseil de classe et modèles de bulletin (§119, §121) : leurs services réutilisent des droits existants — la décision du
        // conseil exige bulletin.generer, les appréciations de matière note.creer, les modèles gabarit_bulletin.creer. Une ligne est
        // créée ou modifiée par le même enregistrement, donc la même permission dans les deux tableaux.
        ["decisionconseilclasse"] = ["bulletin.generer"],
        ["appreciationmatiere"] = ["note.creer"],
        ["gabaritbulletin"] = ["gabarit_bulletin.creer"],
        // Carte scolaire (RAPPORT.md §127.6-E, lot 2) : établir une carte, y compris celle qui en remplace une autre.
        ["cartescolaire"] = ["carte_scolaire.emettre", "carte_scolaire.remplacer"],
        // Signature et cachet (RAPPORT.md §127.5, lot 4) : la direction seule les dépose.
        ["visuelofficiel"] = ["etablissement.signature_gerer"],
        // Volontairement absents : photoeleve (déposée avec l'élève, même raisonnement que lui), eleve et enseignant (CreerEleveAsync, CreerEnseignantAsync et l'import n'ont aucun garde côté client,
        // il n'existe pas de permission « eleve.creer » ni « enseignant.creer » : aucune permission ne pourrait satisfaire une
        // création légitime), enseignantmatiere (créée par ces mêmes chemins), presence (l'appel n'a pas de droit propre).
    };

    private static readonly IReadOnlyDictionary<string, string[]> PermissionsModificationParTable = new Dictionary<string, string[]>
    {
        // Point 7.5 de l'audit (2026-10-19) : Classe a gagné Archiver/Réactiver après le lot 6 — les
        // deux actions partagent la même permission "classe.archiver" (pas de "classe.reactiver"
        // séparée) et se poussent toutes deux comme TypeOperation="Modification", au même titre
        // qu'une simple modification de nom/capacité.
        ["classe"] = ["classe.modifier", "classe.archiver"],
        ["matiere"] = ["matiere.modifier", "matiere.archiver"],
        ["stage"] = ["stage.modifier", "stage.archiver"],
        ["echeancier"] = ["echeancier.modifier"],
        ["depense"] = ["depense.annuler"],
        ["categoriedepense"] = ["categorie_depense.archiver"],
        ["modepaiement"] = ["mode_paiement.archiver"],
        ["creneauedt"] = ["creneau_edt.modifier", "creneau_edt.archiver"],
        ["bulletin"] = ["bulletin.publier"],
        // ExporterListeCandidatsAsync (transmettre), AnnulerTransmissionAsync, MarquerCandidatsConvoquesAsync
        // (convoquer) et AnnulerConvocationAsync (Point 12.1 de l'audit, 2026-10-19 : chaque action
        // réutilise la permission de l'action qu'elle annule) sont des transitions distinctes sur
        // SessionExamen, mais la même valeur TypeOperation="Modification" dans ce protocole ne permet
        // pas de les distinguer ici.
        ["sessionexamen"] = ["session_examen.transmettre", "session_examen.convoquer"],
        ["candidatexamen"] = ["candidat_examen.enregistrer_resultat"],
        // Point 7.3 de l'audit (2026-10-19) : ServiceAffectationsEnseignantsLocal.
        // ArchiverAffectationEnseignantAsync modifie désormais une ligne affectationenseignant
        // après création (retire l'ancien titulaire lors d'un changement) — même permission que
        // la création, voir ArchiverAffectationEnseignantHandler/AffectationsEnseignantsController.
        ["affectationenseignant"] = ["affectation_enseignant.creer"],

        // Point 3.2, lot 7 (2026-10-23, RAPPORT.md §125). Chaque ensemble est un OR qui reprend TOUS les chemins locaux qui modifient la
        // table, y compris les effets en cascade d'un autre service — la raison pour laquelle l'audit s'est fait une table à la fois.
        ["anneescolaire"] = ["annee_scolaire.modifier", "annee_scolaire.archiver"],
        // Archiver une année scolaire archive aussi ses périodes de notation (ServiceAnneesScolairesLocal.ArchiverAsync).
        ["periodenotation"] = ["periode_notation.modifier", "periode_notation.archiver", "annee_scolaire.archiver"],
        ["filiere"] = ["filiere.modifier", "filiere.archiver"],
        // « Choisir le modèle de bulletin d'un niveau » (ServiceModelesBulletinLocal) écrit sur le niveau, sous gabarit_bulletin.creer.
        ["niveauclasse"] = ["niveau_classe.modifier", "niveau_classe.archiver", "gabarit_bulletin.creer"],
        ["typeevaluation"] = ["type_evaluation.modifier", "type_evaluation.archiver"],
        // Renommer exige la permission de création, archiver et restaurer celle d'archivage.
        ["typefrais"] = ["type_frais.creer", "type_frais.archiver"],
        ["periodefrais"] = ["periode_frais.creer", "periode_frais.archiver"],
        // Archiver un type de frais ou une période de frais archive aussi ses tarifs (ServiceTypesFraisLocal, ServicePeriodesFraisLocal).
        ["grilletarifaire"] = ["grille_tarifaire.modifier", "grille_tarifaire.archiver", "type_frais.archiver", "periode_frais.archiver"],
        // Modifier ou changer le statut d'un élève ; modifier ou désactiver un enseignant (leur création n'a aucun garde côté client).
        ["eleve"] = ["eleve.modifier", "eleve.changer_statut"],
        ["enseignant"] = ["enseignant.modifier", "enseignant.desactiver"],
        // Une note se modifie par la modification directe, par la saisie d'une classe entière (note.creer, qui met à jour une note existante) et
        // par la neutralisation, réservée à la direction une fois l'évaluation verrouillée (evaluation.valider : ServiceChoixNotesLocal).
        ["note"] = ["note.modifier", "note.creer", "evaluation.valider"],
        // Modifier, soumettre, valider une évaluation ; l'annuler ou la rétablir relève de la modification ou, une fois soumise, de la direction.
        ["evaluation"] = ["evaluation.modifier", "evaluation.soumettre", "evaluation.valider"],
        ["decisionconseilclasse"] = ["bulletin.generer"],
        ["appreciationmatiere"] = ["note.creer"],
        ["gabaritbulletin"] = ["gabarit_bulletin.creer"],
        // Une carte émise ne change que pour être remplacée ou déclarée perdue (RAPPORT.md §127.6-E, lot 2).
        ["cartescolaire"] = ["carte_scolaire.remplacer"],
        // Remplacer ou retirer la signature ou le cachet.
        ["visuelofficiel"] = ["etablissement.signature_gerer"],
        // Remplacer ou retirer la photo d'un élève : comme la fiche (RAPPORT.md §127.6, lot 5).
        ["photoeleve"] = ["eleve.modifier"],
        // Réglages de l'établissement (tour de sécurité du 2026-10-28) : identité, mentions, règles académiques, numérotation des
        // matricules (ServiceEtablissementLocal, ServiceMatriculesLocal) ; signature numérique de la carte (ServiceVisuelsOfficielsLocal).
        ["etablissement"] = ["etablissement.modifier", "etablissement.signature_gerer"],
        // Synthèse financière : recalculée par l'enregistrement d'un paiement (ServicePaiementsLocal), rien d'autre.
        ["synthesefinanciereeleve"] = ["paiement.creer"],
        // statuteleve, statutenseignant, typefiliere, tuteur, elevetuteur, etablissementcycleactif, etablissementtypeenseignementactif : absents
        // — aucun service local ne les modifie après création (confirmé par l'audit du lot 7), même raisonnement que ci-dessous.
        // coefficientmatiere, documentgenere, inscription : volontairement absentes — aucun
        // Service*Local ne modifie ces lignes après création (confirmé lots 1-5), donc aucune
        // permission ne pourrait jamais satisfaire une Modification poussée sur ces tables. Les y
        // ajouter bloquerait un chemin légitime qui n'existe pas plutôt que d'en fermer un réel —
        // les laisser hors de ce tableau revient au comportement actuel (non revalidé), ce qui est
        // sans risque puisqu'aucun client ne poussera jamais ce cas.
    };

    /// <summary>Gérées par le serveur seul (identité, licence, comptes) : PousserChangementsHandler les refuse avant même d'arriver ici,
    /// avec son propre message.</summary>
    private static readonly HashSet<string> TablesGereesParLeServeur = ["appareil", "utilisateur", "utilisateurrole"];

    /// <summary>Rôles et droits (tour de sécurité du 2026-10-28). Aucun poste n'écrit ces tables (ServiceRolesLocal est en lecture
    /// seule), et elles n'ont pas d'établissement : un lien rôle → droit poussé faisait d'un enseignant un administrateur, et une ligne
    /// de « permission » modifiée valait pour toutes les écoles.</summary>
    private static readonly HashSet<string> TablesDesDroits = ["role", "rolepermission", "permission"];

    /// <summary>Paiement et reçu : le poste les crée en un seul enregistrement (ServicePaiementsLocal) et ne les modifie jamais ; un reçu
    /// s'annule par le serveur (RecusController). Une modification poussée changerait le montant d'un paiement déjà encaissé.</summary>
    private static readonly HashSet<string> TablesSansModificationDepuisUnPoste = ["paiement", "recu"];

    /// <summary>Décision pour <paramref name="nomTable"/>. Une table absente des tableaux reste acceptée (comportement d'avant le
    /// plan « synchronisation fermée par défaut », tâche 3).</summary>
    public static DecisionPoussee Decision(string nomTable, string typeOperation)
    {
        var creation = typeOperation == Creation;
        if (TablesGereesParLeServeur.Contains(nomTable) || TablesDesDroits.Contains(nomTable)
            || (!creation && TablesSansModificationDepuisUnPoste.Contains(nomTable)))
            return new DecisionPoussee(NatureDecisionPoussee.Refusee, []);

        var parTable = creation ? PermissionsCreationParTable : PermissionsModificationParTable;
        return parTable.TryGetValue(nomTable, out var droits)
            ? new DecisionPoussee(NatureDecisionPoussee.ParDroits, droits)
            : new DecisionPoussee(NatureDecisionPoussee.Ouverte, []);
    }

    /// <summary>Tables dont la décision est écrite pour <paramref name="typeOperation"/> (pas seulement déduite de leur absence).</summary>
    public static IReadOnlyCollection<string> TablesDecidees(string typeOperation)
    {
        var creation = typeOperation == Creation;
        var decidees = new HashSet<string>(creation ? PermissionsCreationParTable.Keys : PermissionsModificationParTable.Keys);
        decidees.UnionWith(TablesGereesParLeServeur);
        decidees.UnionWith(TablesDesDroits);
        if (!creation) decidees.UnionWith(TablesSansModificationDepuisUnPoste);
        return decidees;
    }

    /// <summary>Lève une <see cref="DomainException"/> si l'appelant ne peut pas pousser cette écriture.</summary>
    public static void Exiger(IReadOnlyList<string>? permissionsAppelant, string nomTable, string typeOperation)
    {
        var decision = Decision(nomTable, typeOperation);
        switch (decision.Nature)
        {
            case NatureDecisionPoussee.Ouverte:
                return;
            case NatureDecisionPoussee.Refusee when TablesDesDroits.Contains(nomTable):
                throw new DomainException(
                    "Les rôles et les droits sont gérés exclusivement par le serveur — aucune modification n'est acceptée depuis un poste.");
            case NatureDecisionPoussee.Refusee when TablesSansModificationDepuisUnPoste.Contains(nomTable):
                throw new DomainException(
                    $"Un {nomTable} enregistré ne se modifie pas depuis un poste. Pour une erreur, annulez le reçu depuis Finances.");
            case NatureDecisionPoussee.Refusee:
                throw new DomainException(
                    $"Cette modification ne se synchronise pas depuis un poste ({nomTable}) : elle se fait sur le serveur, connecté à internet.");
        }

        var permissions = permissionsAppelant ?? [];
        if (!decision.Droits.Any(permissions.Contains))
        {
            throw new DomainException(
                $"Vous n'avez pas la permission nécessaire pour synchroniser cette modification ({nomTable}). Demandez à un administrateur de le faire.");
        }
    }
}
