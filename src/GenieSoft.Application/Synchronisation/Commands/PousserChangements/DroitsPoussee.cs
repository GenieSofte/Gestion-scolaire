using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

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
    /// Client). Depuis le 2026-10-28, une table absente de ce tableau et des ensembles ci-dessous est
    /// REFUSÉE : un poste trafiqué pousse précisément ce qu'aucun poste honnête n'envoie, et le test
    /// DroitsPousseeTests.Chaque_table_synchronisee_a_une_decision_ecrite oblige à décider de toute
    /// nouvelle table (plan « synchronisation fermée par défaut »). "Modification" ici regroupe TOUTE
    /// transition qui n'est pas une Création (Modifier ET Archiver partagent la même valeur
    /// TypeOperation="Modification" dans ce protocole, qui ne distingue pas les actions fines) : la
    /// liste associée est un ensemble OR — n'importe laquelle de ces permissions suffit, jamais toutes
    /// à la fois.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> PermissionsCreationParTable = new Dictionary<string, string[]>
    {
        ["classe"] = ["classe.creer"],
        ["matiere"] = ["matiere.creer"],
        ["stage"] = ["stage.creer"],
        // Finances, Travail 2a : l'inscription applique d'office les frais obligatoires ; sans echeancier.creer, PousserChangementsHandler
        // n'accepte que le frais exact du moteur (VerifierFraisAutomatiqueAsync).
        ["echeancier"] = ["echeancier.creer", "inscription.creer"],
        ["depense"] = ["depense.creer"],
        // Salaire prévu (spec 2026-11-03) : ServiceSalairesLocal.DefinirRemunerationAsync, sous le droit de créer une dépense.
        ["remunerationenseignant"] = ["depense.creer"],
        ["categoriedepense"] = ["categorie_depense.creer"],
        ["modepaiement"] = ["mode_paiement.creer"],
        ["creneauedt"] = ["creneau_edt.creer"],
        ["periodeedt"] = ["creneau_edt.creer"],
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
        // Finances, Travail 2 : tout le paramétrage des frais (types, périodes, tarifs, dates limites, classes exclues) relève d'un seul
        // droit, frais.parametrer (direction et comptabilité), le même que le poste exige avant d'enregistrer.
        ["typefrais"] = [DroitsFrais.Parametrer],
        ["echeancefrais"] = [DroitsFrais.Parametrer],
        ["classeexcluefrais"] = [DroitsFrais.Parametrer],
        ["periodefrais"] = [DroitsFrais.Parametrer],
        ["grilletarifaire"] = [DroitsFrais.Parametrer],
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
        // Synchronisation fermée par défaut (2026-10-28) : les droits sont ceux des routes du serveur pour la même action
        // (ElevesController, EnseignantsController, PresencesController), relevés avec le chemin du poste qui écrit la ligne.
        ["eleve"] = ["eleve.creer"],                                    // ServiceElevesLocal.CreerEleveAsync (formulaire et import)
        ["enseignant"] = ["enseignant.creer"],                          // ServiceEnseignantsLocal.CreerEnseignantAsync
        ["enseignantmatiere"] = ["enseignant.creer", "enseignant.modifier"], // matières d'un enseignant, à la création et à la modification
        ["photoeleve"] = ["eleve.creer", "eleve.modifier"],             // ServicePhotoEleve : nouvel élève, puis sa fiche
        ["documenteleve"] = ["document_eleve.creer"],                   // fiche élève › Documents : « Marquer fournie » (RAPPORT.md §159)
        ["typedocument"] = ["type_document.creer"],                     // Paramètres › Pièces du dossier
        ["historiquestatuteleve"] = ["eleve.changer_statut"],           // ServiceElevesLocal.ChangerStatutAsync
        ["presence"] = ["presence.creer"],                              // l'appel (ServicePresencesLocal.CreerPresenceAsync)
        ["historiquepresence"] = ["presence.creer", "presence.modifier", "presence.justifier"], // les trois écritures de ServicePresencesLocal
        ["journalauditnotes"] = ["note.creer", "note.modifier", "evaluation.modifier", "evaluation.valider"], // ServiceNotesLocal, ServiceChoixNotesLocal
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
        ["echeancier"] = ["echeancier.modifier", "recu.annuler"],      // Travail 16 : l'annulation d'un reçu recalcule ses échéances
        // §223 : une inscription ne se modifie que pour changer de classe (revérifié par PousserChangementsHandler.VerifierChangementClasseAsync).
        ["inscription"] = ["inscription.changer_classe"],
        ["depense"] = ["depense.annuler"],
        // Travail 16 : un reçu se modifie depuis un poste pour une seule chose, son annulation (revérifiée par PousserChangementsHandler).
        ["recu"] = ["recu.annuler"],
        ["remunerationenseignant"] = ["depense.creer"],
        ["categoriedepense"] = ["categorie_depense.archiver"],
        ["modepaiement"] = ["mode_paiement.archiver"],
        ["creneauedt"] = ["creneau_edt.modifier", "creneau_edt.archiver"],
        ["periodeedt"] = ["creneau_edt.modifier", "creneau_edt.archiver"],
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
        // Finances, Travail 2 : un seul droit pour tout le paramétrage des frais, y compris l'archivage en cascade des tarifs.
        ["typefrais"] = [DroitsFrais.Parametrer],
        ["echeancefrais"] = [DroitsFrais.Parametrer],
        ["classeexcluefrais"] = [DroitsFrais.Parametrer],
        ["periodefrais"] = [DroitsFrais.Parametrer],
        ["grilletarifaire"] = [DroitsFrais.Parametrer],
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
        ["documenteleve"] = ["document_eleve.creer"],                   // marquer / retirer une pièce
        ["typedocument"] = ["type_document.creer"],                     // renommer, rendre obligatoire, désactiver
        // Réglages de l'établissement (tour de sécurité du 2026-10-28) : identité, mentions, règles académiques, numérotation des
        // matricules (ServiceEtablissementLocal, ServiceMatriculesLocal) ; signature numérique de la carte (ServiceVisuelsOfficielsLocal).
        ["etablissement"] = ["etablissement.modifier", "etablissement.signature_gerer"],
        // Synthèse financière : recalculée par l'enregistrement d'un paiement ou l'annulation d'un reçu (ServiceRecusLocal).
        ["synthesefinanciereeleve"] = ["paiement.creer", "recu.annuler"],
        // Synchronisation fermée par défaut (2026-10-28).
        ["presence"] = ["presence.modifier", "presence.justifier"],     // ModifierPresenceAsync, JustifierAsync (+ règle de justification du handler)
        ["synthesebulletin"] = ["bulletin.publier"],                    // ServiceBulletinsLocal.PublierBulletinAsync (RenseignerDecision)
    };

    /// <summary>Gérées par le serveur seul (identité, licence, comptes) : PousserChangementsHandler les refuse avant même d'arriver ici,
    /// avec son propre message.</summary>
    // remboursement (Finances, Travail 1b) : l'argent sort de la caisse ; seul l'appel en ligne POST /api/remboursements, sous verrou
    // de l'élève, l'enregistre. Hors ligne, deux postes pourraient rendre deux fois le même crédit.
    private static readonly HashSet<string> TablesGereesParLeServeur = ["appareil", "utilisateur", "utilisateurrole", "remboursement"];

    /// <summary>Rôles et droits (tour de sécurité du 2026-10-28). Aucun poste n'écrit ces tables (ServiceRolesLocal est en lecture
    /// seule), et elles n'ont pas d'établissement : un lien rôle → droit poussé faisait d'un enseignant un administrateur, et une ligne
    /// de « permission » modifiée valait pour toutes les écoles.</summary>
    private static readonly HashSet<string> TablesDesDroits = ["role", "rolepermission", "permission"];

    /// <summary>Paiement : le poste le crée avec son reçu (ServicePaiementsLocal) et ne le modifie jamais. Une modification poussée
    /// changerait le montant d'un paiement déjà encaissé. Le reçu, lui, peut être annulé (Travail 16).</summary>
    private static readonly HashSet<string> TablesSansModificationDepuisUnPoste = ["paiement"];

    /// <summary>Tables qu'aucun chemin du poste n'écrit, ni en création ni en modification (inventaire du 2026-10-28 : aucun
    /// <c>new T(...)</c>, aucune méthode d'entité appelée, dépôts locaux sans appelant). Elles s'écrivent par le serveur, en ligne
    /// (sanctions, incidents, autorisations de sortie, alertes, barèmes, synthèses de période), ou jamais (journaux du serveur).</summary>
    private static readonly HashSet<string> TablesJamaisEcritesParUnPoste =
    [
        "alerteabsence", "autorisationsortie", "baremenotation", "historiquescolaire", "incidentdisciplinaire",
        "journalconflit", "journalsynchronisation", "lignebulletin", "motifabsence", "sanction", "syntheseperiodeeleve",
        "typeincident", "typesanction",
    ];

    /// <summary>Créées par le serveur seul : bulletins et leur synthèse (génération en ligne), établissement (amorçage).</summary>
    private static readonly HashSet<string> TablesCreeesParLeServeur = ["bulletin", "synthesebulletin", "etablissement"];

    /// <summary>Créations ouvertes à tout compte connecté : l'audit local (JournalAuditDecisions, depuis n'importe quel service) et
    /// l'acceptation des conditions (revalidée par PousserChangementsHandler.ValiderAcceptationConditions). Limite connue : l'utilisateur
    /// d'une entrée d'audit poussée est déclaratif — un poste trafiqué peut l'attribuer à un autre compte de la même école.</summary>
    private static readonly HashSet<string> TablesOuvertesEnCreation = ["journalaudit", "acceptationconditions"];

    /// <summary>Le poste crée ces lignes et ne les modifie jamais (revérifié le 2026-10-28 : aucune méthode de modification, ni
    /// MarquerSupprime/Restaurer, appelée sur le poste). Un journal, un historique ou une inscription ne se réécrivent pas après coup.</summary>
    private static readonly HashSet<string> TablesCreeesSeulement =
    [
        "acceptationconditions", "coefficientmatiere", "documentgenere", "elevetuteur", "enseignantmatiere", "etablissementcycleactif",
        "etablissementtypeenseignementactif", "historiquepresence", "historiquestatuteleve", "journalaudit",
        "journalauditnotes", "statuteleve", "statutenseignant", "tuteur", "typefiliere",
    ];

    /// <summary>Décision pour <paramref name="nomTable"/>. Une table sans décision écrite est refusée.</summary>
    public static DecisionPoussee Decision(string nomTable, string typeOperation)
    {
        var creation = typeOperation == Creation;
        if (TablesGereesParLeServeur.Contains(nomTable) || TablesDesDroits.Contains(nomTable) || TablesJamaisEcritesParUnPoste.Contains(nomTable)
            || (creation && TablesCreeesParLeServeur.Contains(nomTable))
            || (!creation && (TablesSansModificationDepuisUnPoste.Contains(nomTable) || TablesCreeesSeulement.Contains(nomTable))))
            return new DecisionPoussee(NatureDecisionPoussee.Refusee, []);

        if (creation && TablesOuvertesEnCreation.Contains(nomTable))
            return new DecisionPoussee(NatureDecisionPoussee.Ouverte, []);

        var parTable = creation ? PermissionsCreationParTable : PermissionsModificationParTable;
        return parTable.TryGetValue(nomTable, out var droits)
            ? new DecisionPoussee(NatureDecisionPoussee.ParDroits, droits)
            : new DecisionPoussee(NatureDecisionPoussee.Refusee, []);
    }

    /// <summary>Tables dont la décision est écrite pour <paramref name="typeOperation"/> (pas seulement déduite de leur absence).</summary>
    public static IReadOnlyCollection<string> TablesDecidees(string typeOperation)
    {
        var creation = typeOperation == Creation;
        var decidees = new HashSet<string>(creation ? PermissionsCreationParTable.Keys : PermissionsModificationParTable.Keys);
        decidees.UnionWith(TablesGereesParLeServeur);
        decidees.UnionWith(TablesDesDroits);
        decidees.UnionWith(TablesJamaisEcritesParUnPoste);
        if (creation)
        {
            decidees.UnionWith(TablesCreeesParLeServeur);
            decidees.UnionWith(TablesOuvertesEnCreation);
        }
        else
        {
            decidees.UnionWith(TablesSansModificationDepuisUnPoste);
            decidees.UnionWith(TablesCreeesSeulement);
        }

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
            case NatureDecisionPoussee.Refusee when nomTable == "remboursement":
                throw new DomainException("Un remboursement se fait avec une connexion internet : il fait sortir de l'argent de la caisse.");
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
