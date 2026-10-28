using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;
using Microsoft.Extensions.Logging;

namespace GenieSoft.Application.Synchronisation.Commands.PousserChangements;

/// <summary>Route génériquement vers n'importe quelle table listée dans
/// EntitesSynchronisables (voir la feuille de route de synchronisation,
/// étape 5) via IRegistreEntitesSynchronisables — plus de branche par
/// entité.</summary>
public sealed class PousserChangementsHandler
    : IRequestHandler<PousserChangementsCommand, IReadOnlyList<ResultatChangementDto>>
{
    private const string NomChampEtablissement = nameof(EntiteEtablissement.EtablissementId);

    /// <summary>Champs que le serveur seul doit faire évoluer, jamais un client via
    /// POST /api/sync/push — même raisonnement que EcarterEtablissementUsurpe (ci-dessous)
    /// pour EtablissementId, étendu table par table. MaxAppareils protège le futur quota
    /// (non encore appliqué, mais jamais poussable dès maintenant). EstSuspendu/
    /// MotifSuspension/DateSuspension protègent la suspension d'établissement (revue finale
    /// du plan, correctif Critique du 2026-10-13) : sans ce retrait, l'Administrateur de
    /// l'établissement suspendu lui-même — qui détient la permission
    /// synchronisation.pousser utilisée par la boucle de synchro ordinaire, et dont le
    /// jeton reste valide jusqu'à 8h après la suspension — pourrait pousser une
    /// Modification sur la table "etablissement" avec EstSuspendu=false et un horodatage
    /// plus récent que celui posé par le tableau de bord, que la fusion générique par
    /// réflexion (FusionChampsHelper.AppliquerChangement) appliquerait silencieusement :
    /// une auto-réactivation qui annulerait purement et simplement la fonctionnalité. La
    /// table "appareil" elle-même N'APPARAÎT PLUS ICI depuis le correctif C1 résiduel (2e
    /// revue finale du 2026-10-13, voir TraiterChangementAsync) : un retrait champ par
    /// champ ne protégeait pas une Création, qui passe par
    /// FusionChampsHelper.CreerEtAppliquer (réflexion, contourne le constructeur) et
    /// pouvait donc forger DateCreation — exploitée par Appareil.EstBloque (repli sur
    /// DateCreation quand DateDebutAttente est nul) pour rendre un appareil jamais bloqué.
    /// La table entière est désormais rejetée au point d'entrée, avant même d'atteindre
    /// cette liste.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> ChampsServeurAuthoritatifsParTable = new Dictionary<string, string[]>
    {
        ["etablissement"] = new[]
        {
            nameof(Etablissement.MaxAppareils),
            nameof(Etablissement.EstSuspendu),
            nameof(Etablissement.MotifSuspension),
            nameof(Etablissement.DateSuspension),
            // Copie de la fiche du pays (RAPPORT.md §127.10) : seul le référentiel du serveur la fait évoluer ; les mentions
            // officielles, elles, appartiennent à l'école et restent modifiables depuis le poste.
            nameof(Etablissement.NomPays),
            nameof(Etablissement.CouleursDrapeau),
            nameof(Etablissement.RegionsPays),
            nameof(Etablissement.LibelleDirectionRegionalePays),
            // Clé du code de contrôle des cartes (RAPPORT.md §127.7, lot 6) : un poste qui la changerait ferait passer ses propres fausses cartes.
            nameof(Etablissement.CleVerificationCarte),
            // Matricules (RAPPORT.md §139) : posé par le serveur à la première plage attribuée ; un poste qui le retirerait rouvrirait la saisie manuelle.
            nameof(Etablissement.MatriculeAutomatiqueVerrouille),
        },
    };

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

    /// <summary>Lève si aucune des permissions associées à (table, opération) n'est détenue par
    /// l'appelant. Ne lève jamais pour une table absente des deux tableaux ci-dessus : c'est le point
    /// exprès où ce correctif s'arrête (voir leur commentaire).</summary>
    private static void ExigerPermissionDeSynchronisation(
        IReadOnlyList<string>? permissionsAppelant, string nomTable, string typeOperation)
    {
        var parTable = typeOperation == "Creation" ? PermissionsCreationParTable : PermissionsModificationParTable;
        if (!parTable.TryGetValue(nomTable, out var permissionsAcceptees))
        {
            return;
        }

        var permissions = permissionsAppelant ?? [];
        if (!permissionsAcceptees.Any(permissions.Contains))
        {
            throw new DomainException(
                $"Vous n'avez pas la permission nécessaire pour synchroniser cette modification ({nomTable}). Demandez à un administrateur de le faire.");
        }
    }

    private static (IReadOnlyDictionary<string, JsonElement> Champs, IReadOnlyDictionary<string, DateTime> Horodatages)
        EcarterChampsServeurAuthoritatifs(
            string nomTable,
            IReadOnlyDictionary<string, JsonElement> champs,
            IReadOnlyDictionary<string, DateTime> horodatages)
    {
        if (!ChampsServeurAuthoritatifsParTable.TryGetValue(nomTable, out var champsProteges))
        {
            return (champs, horodatages);
        }

        var champsFiltres = new Dictionary<string, JsonElement>(champs);
        var horodatagesFiltres = new Dictionary<string, DateTime>(horodatages);
        foreach (var champ in champsProteges)
        {
            champsFiltres.Remove(champ);
            horodatagesFiltres.Remove(champ);
        }

        return (champsFiltres, horodatagesFiltres);
    }

    private readonly IRegistreEntitesSynchronisables _registre;
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IJournalConflitRepository _journauxConflit;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _horloge;
    private readonly ILogger<PousserChangementsHandler>? _logger;
    private readonly ICartesScolairesRepository? _cartesScolaires;
    private readonly IVisuelsOfficielsRepository? _visuelsOfficiels;
    private readonly IPhotosElevesRepository? _photosEleves;

    public PousserChangementsHandler(
        IRegistreEntitesSynchronisables registre,
        IChangementServeurRepository changementsServeur,
        IJournalConflitRepository journauxConflit,
        IJournalAuditRepository journalAudit,
        IUnitOfWork uow,
        IDateTimeProvider horloge,
        ILogger<PousserChangementsHandler>? logger = null,
        ICartesScolairesRepository? cartesScolaires = null,
        IVisuelsOfficielsRepository? visuelsOfficiels = null,
        IPhotosElevesRepository? photosEleves = null)
    {
        _registre = registre;
        _changementsServeur = changementsServeur;
        _journauxConflit = journauxConflit;
        _journalAudit = journalAudit;
        _uow = uow;
        _horloge = horloge;
        _logger = logger;
        _cartesScolaires = cartesScolaires;
        _visuelsOfficiels = visuelsOfficiels;
        _photosEleves = photosEleves;
    }

    public async Task<IReadOnlyList<ResultatChangementDto>> Handle(PousserChangementsCommand request, CancellationToken ct)
    {
        var resultats = new List<ResultatChangementDto>();

        // RAPPORT.md §83 : pendant l'application d'un changement poussé, FusionChampsHelper
        // pose l'horodatage correct de chaque champ touché (celui du client émetteur) —
        // TraiterChangementAsync ajoute l'entité concernée à EntitesSynchroniseesEnCours
        // pour que HorodatageChampsInterceptor ne la réhorodate pas avec l'heure de
        // TRAITEMENT serveur à la sauvegarde qui suit (ce qui écrasait sinon silencieusement
        // ce travail) — sans toucher au réhorodatage normal d'une AUTRE entité ajoutée en
        // effet de bord dans la même sauvegarde, par ex. un JournalAudit (voir
        // IContexteSynchronisable pour le détail complet).
        if (request.VersionProtocole < 2)
        {
            // Ancien client : lot atomique, comportement historique (une exception annule tout).
            try
            {
                foreach (var changement in request.Changements)
                    resultats.Add(await TraiterChangementAsync(request, changement, ct));

                await _uow.EnregistrerAsync(ct);
            }
            finally
            {
                _uow.EntitesSynchroniseesEnCours.Clear();
            }

            return resultats;
        }

        // Client à jour : chaque changement est isolé, un élément défectueux ne fait jamais perdre le lot.
        foreach (var changement in request.Changements)
        {
            try
            {
                // Le résultat n'est ajouté qu'APRÈS l'enregistrement réussi : sinon un échec d'enregistrement
                // laisserait un résultat "Applique" suivi d'un "Rejete" pour le même changement.
                var resultat = await TraiterChangementAsync(request, changement, ct);
                await _uow.EnregistrerAsync(ct);
                resultats.Add(resultat);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _uow.AbandonnerChangements();
                _logger?.LogWarning(ex, "Changement {IdChangementClient} rejeté ({NomTable})", changement.IdChangementClient, changement.NomTable);
                resultats.Add(new ResultatChangementDto(changement.IdChangementClient, "Rejete", null, MotifCourt(ex)));
            }
            finally
            {
                _uow.EntitesSynchroniseesEnCours.Clear();
            }
        }

        return resultats;
    }

    /// <summary>Revalide une carte scolaire poussée (RAPPORT.md §127.6-D, lot 2) : une carte qui n'est plus valable ne change plus de statut,
    /// et un élève n'a qu'une carte valable par année, même quand deux postes hors ligne en ont établi une chacun.</summary>
    private async Task VerifierCarteScolaireAsync(CarteScolaire carte, StatutCarteScolaire? statutAvant, CancellationToken ct)
    {
        if (statutAvant is { } avant && avant != StatutCarteScolaire.Valable && carte.Statut != avant)
        {
            throw new DomainException($"La carte n° {carte.Numero} n'est plus valable : elle ne peut plus changer de statut.");
        }

        if (statutAvant is null && carte.Statut == StatutCarteScolaire.Valable && _cartesScolaires is not null
            && await _cartesScolaires.ExisteAutreCarteValableAsync(carte.EtablissementId, carte.EleveId, carte.AnneeScolaireId, carte.Id, ct))
        {
            throw new DomainException(
                $"L'élève a déjà une carte valable pour cette année : la carte n° {carte.Numero} est refusée. Remplacez la carte existante si une nouvelle carte est nécessaire.");
        }
    }

    /// <summary>Revalide une signature ou un cachet poussés (RAPPORT.md §127.5, lot 4) : un PNG valide et cohérent (dimensions, empreinte), et une seule
    /// image active de chaque type, même quand deux postes hors ligne en ont déposé une chacun.</summary>
    private async Task VerifierVisuelOfficielAsync(VisuelOfficiel visuel, bool creation, CancellationToken ct)
    {
        visuel.VerifierCoherence();
        if (creation && !visuel.EstSupprime && _visuelsOfficiels is not null
            && await _visuelsOfficiels.ExisteAutreActifAsync(visuel.EtablissementId, visuel.Type, visuel.Id, ct))
        {
            throw new DomainException(
                $"L'établissement a déjà {VisuelOfficiel.Designation(visuel.Type)} : remplacez l'image existante plutôt que d'en déposer une seconde.");
        }
    }

    /// <summary>Revalide une photo d'élève poussée (RAPPORT.md §127.6, lot 5) : un JPEG 600 × 800 cohérent (dimensions, empreinte), et une seule photo
    /// active par élève, même quand deux postes hors ligne en ont pris une chacun.</summary>
    private async Task VerifierPhotoEleveAsync(PhotoEleve photo, bool creation, CancellationToken ct)
    {
        photo.VerifierCoherence();
        if (creation && !photo.EstSupprime && _photosEleves is not null
            && await _photosEleves.ExisteAutreActiveAsync(photo.EtablissementId, photo.EleveId, photo.Id, ct))
        {
            throw new DomainException("L'élève a déjà une photo : remplacez la photo existante plutôt que d'en ajouter une seconde.");
        }
    }

    private static string MotifCourt(Exception ex)
    {
        var interne = ex;
        while (interne.InnerException is not null) interne = interne.InnerException;
        var message = interne.Message;
        return message.Length <= 300 ? message : message[..300];
    }

    private async Task<ResultatChangementDto> TraiterChangementAsync(
        PousserChangementsCommand request, ChangementEntrantDto changement, CancellationToken ct)
    {
        var typeEntite = EntitesSynchronisables.ObtenirType(changement.NomTable)
            ?? throw new NotSupportedException(MotifsRejetSynchronisation.TableNonSupportee(changement.NomTable));

        // Corrige C1 résiduel (2e revue finale du 2026-10-13) : la table appareil est
        // gérée à 100% par le serveur (identité ET licence), via les seuls handlers dédiés
        // CreerAppareilCommand (boucle de synchro) et EnregistrerContactLicenceAppareilCommand
        // (connexion) — jamais par ce mécanisme générique push-et-fusionne. Un retrait
        // champ-par-champ (ChampsServeurAuthoritatifsParTable, approche précédente) protégeait
        // une Modification mais pas une Création : celle-ci passe par
        // FusionChampsHelper.CreerEtAppliquer, qui contourne le constructeur du domaine par
        // réflexion et peut donc positionner N'IMPORTE QUEL champ public, y compris
        // DateCreation — sur laquelle Appareil.EstBloque se replie quand DateDebutAttente est
        // nul, rendant un appareil planté avec une DateCreation forgée dans le futur jamais
        // bloqué. Aucun client n'a de raison légitime de pousser quoi que ce soit sur cette
        // table (confirmé : ServiceAppareilsLocal est lecture seule côté client) — on bloque
        // donc la table entière ici, avant même d'atteindre la logique de fusion générique.
        if (changement.NomTable == "appareil")
        {
            throw new DomainException(
                "La table appareil est gérée exclusivement par le serveur (identité et licence) — aucune modification n'est acceptée depuis un client.");
        }

        // Corrige la faille de contournement RBAC découverte le 2026-10-17 : un
        // ServiceUtilisateursLocal (SQLite) créait/modifiait des utilisateurs et des
        // rôles entièrement hors ligne, puis les poussait ici — ce chemin générique
        // n'effectue AUCUNE revalidation de permission par table/action, seulement le
        // contrôle générique "synchronisation.pousser" sur le contrôleur. Un compte
        // Comptable/Enseignant/Secretariat/VieScolaire, qui possède cette permission
        // pour la synchro ordinaire, pouvait ainsi pousser une Modification sur
        // "utilisateurrole" (changement de rôle, y compris vers Administrateur) ou sur
        // "utilisateur" (statut actif/inactif d'un autre compte, y compris
        // l'Administrateur) sans jamais passer par les endpoints REST dédiés et leurs
        // [RequierPermission] (UtilisateursController). Comme pour "appareil", aucun
        // client n'a de raison légitime de pousser sur ces deux tables : la gestion des
        // utilisateurs doit transiter par ServiceUtilisateurs (HTTP, endpoints dédiés),
        // jamais par le mécanisme générique push-et-fusionne.
        if (changement.NomTable == "utilisateur" || changement.NomTable == "utilisateurrole")
        {
            throw new DomainException(
                "La gestion des utilisateurs et des rôles est gérée exclusivement par le serveur via les endpoints dédiés — aucune modification n'est acceptée depuis un client via la synchronisation générique.");
        }

        // Tour de sécurité du 2026-10-28 : rôles et droits, même raisonnement. Aucun poste n'écrit ces tables (ServiceRolesLocal est en
        // lecture seule), et elles n'ont pas d'établissement : un lien rôle → droit poussé faisait d'un enseignant un administrateur, et
        // une ligne de « permission » modifiée valait pour toutes les écoles.
        if (TablesDesDroits.Contains(changement.NomTable))
        {
            throw new DomainException(
                "Les rôles et les droits sont gérés exclusivement par le serveur — aucune modification n'est acceptée depuis un poste.");
        }

        // Paiement et reçu : le poste les crée en un seul enregistrement (ServicePaiementsLocal) et ne les modifie jamais ; un reçu
        // s'annule par le serveur (RecusController). Une modification poussée changerait le montant d'un paiement déjà encaissé.
        if (changement.TypeOperation != "Creation" && TablesSansModificationDepuisUnPoste.Contains(changement.NomTable))
        {
            throw new DomainException(
                $"Un {changement.NomTable} enregistré ne se modifie pas depuis un poste. Pour une erreur, annulez le reçu depuis Finances.");
        }

        if (changement.NomTable == NomTableAcceptationConditions)
        {
            ValiderAcceptationConditions(request, changement);
        }

        ExigerPermissionDeSynchronisation(request.Permissions, changement.NomTable, changement.TypeOperation);

        if (await _changementsServeur.ExisteAvecIdChangementClientAsync(request.EtablissementId, changement.IdChangementClient, ct))
        {
            return new ResultatChangementDto(changement.IdChangementClient, "Applique", null);
        }

        var maintenant = _horloge.Maintenant;
        string statut;
        Guid? journalConflitId = null;

        if (changement.TypeOperation == "Creation")
        {
            var entiteExistante = await _registre.ObtenirParIdAsync(changement.NomTable, changement.EnregistrementId, ct);
            if (entiteExistante is null)
            {
                var (champs, horodatages) = ForcerEtablissement(
                    typeEntite, changement.Champs, changement.HorodatagesChamps, request.EtablissementId, maintenant);
                (champs, horodatages) = EcarterChampsServeurAuthoritatifs(changement.NomTable, champs, horodatages);

                var nouvelleEntite = FusionChampsHelper.CreerEtAppliquer(
                    typeEntite, changement.EnregistrementId, champs, horodatages);
                if (nouvelleEntite is CarteScolaire carte) await VerifierCarteScolaireAsync(carte, null, ct);
                if (nouvelleEntite is VisuelOfficiel visuel) await VerifierVisuelOfficielAsync(visuel, creation: true, ct);
                if (nouvelleEntite is PhotoEleve photo) await VerifierPhotoEleveAsync(photo, creation: true, ct);
                if (nouvelleEntite is Presence presenceCreee) VerifierJustificationPresence(request.Permissions, presenceCreee, justificationAvant: null);
                _registre.Ajouter(nouvelleEntite);
                _uow.EntitesSynchroniseesEnCours.Add(nouvelleEntite);

                AjouterAuditPaiementOuRecuPousse(request, changement, champs, maintenant);
                AjouterAuditAcceptationConditions(request, changement, champs, maintenant);
            }

            statut = "Applique";
        }
        else
        {
            var entite = await _registre.ObtenirParIdAsync(changement.NomTable, changement.EnregistrementId, ct)
                ?? throw new RessourceReferenceeIntrouvableException(changement.NomTable);

            // Le registre générique cherche par clé primaire seule : c'est
            // volontaire pour Permission (aucun EtablissementId) et
            // Role/RolePermission (EtablissementId nullable = ligne
            // système). Pour les entités qui portent un établissement
            // OBLIGATOIRE (Eleve, Utilisateur, UtilisateurRole) ou un
            // établissement résolu NON-NULL via IEntiteHybrideEtablissement
            // (une ligne personnalisée d'une entité marquée
            // IEntiteHybrideEtablissement, par exemple), c'est une
            // frontière de sécurité : sans ce contrôle, un client authentifié pour
            // l'établissement X pourrait modifier la ligne d'un
            // établissement Y en devinant son GUID. Une ligne système
            // (établissement résolu à null) n'a aucune vérification, comme
            // Permission/Role aujourd'hui. On renvoie la MÊME erreur que
            // "introuvable" pour ne pas révéler que la ligne existe
            // ailleurs.
            var etablissementResolu = EntiteEtablissementHelper.ObtenirEtablissementId(entite);
            if (etablissementResolu is not null && etablissementResolu != request.EtablissementId)
            {
                throw new RessourceReferenceeIntrouvableException(changement.NomTable);
            }

            // Ligne système (tour de sécurité du 2026-10-28) : fournie par GénieSchool et commune à toutes les écoles. Aucun poste ne la
            // modifie (le domaine le refuse) ; l'accepter laissait un compte d'une seule école changer les données de toutes. Même
            // réponse que « introuvable » : elle n'appartient pas à l'école de l'appelant.
            if (entite is IEntiteHybrideEtablissement { EtablissementId: null })
            {
                throw new RessourceReferenceeIntrouvableException(changement.NomTable);
            }

            // Même raisonnement pour la charge utile elle-même : un client
            // ne réaffecte JAMAIS une ligne à un autre établissement en
            // poussant simplement le champ EtablissementId. On écarte le
            // champ usurpé plutôt que de le réhorodater, pour ne pas
            // relancer inutilement un aller-retour de synchronisation.
            var (champsModification, horodatagesModification) = EcarterEtablissementUsurpe(
                changement.Champs, changement.HorodatagesChamps, request.EtablissementId);
            (champsModification, horodatagesModification) = EcarterChampsServeurAuthoritatifs(
                changement.NomTable, champsModification, horodatagesModification);

            var statutCarteAvant = (entite as CarteScolaire)?.Statut;
            var justificationAvant = (entite as Presence)?.JustificationStatut;
            var resultatFusion = FusionChampsHelper.AppliquerChangement(entite, champsModification, horodatagesModification);
            if (entite is CarteScolaire carteModifiee) await VerifierCarteScolaireAsync(carteModifiee, statutCarteAvant, ct);
            if (entite is VisuelOfficiel visuelModifie) await VerifierVisuelOfficielAsync(visuelModifie, creation: false, ct);
            if (entite is PhotoEleve photoModifiee) await VerifierPhotoEleveAsync(photoModifiee, creation: false, ct);
            if (entite is Etablissement etablissementModifie) VerifierNumerotationMatricule(etablissementModifie);
            if (entite is Presence presenceModifiee) VerifierJustificationPresence(request.Permissions, presenceModifiee, justificationAvant);
            _uow.EntitesSynchroniseesEnCours.Add(entite);

            if (resultatFusion.AUnConflit)
            {
                var donneesConflit = JsonSerializer.Serialize(resultatFusion.Conflits);
                var conflit = new JournalConflit(
                    request.EtablissementId, changement.NomTable, changement.EnregistrementId,
                    request.AppareilId, null, donneesConflit, maintenant);
                _journauxConflit.Ajouter(conflit);
                statut = "Conflit";
                journalConflitId = conflit.Id;
            }
            else
            {
                statut = "Fusionne";
            }
        }

        var typeOperationJournal = changement.TypeOperation == "Creation" ? "Creation" : "Modification";
        _changementsServeur.Ajouter(new ChangementServeur(
            request.EtablissementId, changement.NomTable, changement.EnregistrementId, typeOperationJournal,
            changement.IdChangementClient, maintenant));

        return new ResultatChangementDto(changement.IdChangementClient, statut, journalConflitId);

    }

    /// <summary>Numérotation des matricules (RAPPORT.md §139) : la fusion générique contourne le domaine, donc ses règles sont revérifiées ici —
    /// modèle valide, et pas de retour à la saisie manuelle une fois des numéros attribués.</summary>
    private static void VerifierNumerotationMatricule(Etablissement etablissement)
    {
        if (etablissement.MatriculeAutomatiqueVerrouille && !etablissement.GenerationMatriculeAutomatique)
            throw new DomainException(ReglesMatricule.MessageRetourManuelInterdit);

        var validation = ReglesMatricule.Valider(etablissement.FormatMatricule);
        if (!validation.EstValide)
            throw new DomainException(validation.Erreurs[0].Message);
    }

    /// <summary>Justification d'une absence (tour de sécurité du 2026-10-28) : sur le poste, elle exige presence.justifier
    /// (ServicePresencesLocal.JustifierAsync), et une présence y est toujours créée sans justification. La poussée revérifie ce droit dès que
    /// la justification change, sinon un poste trafiqué ferait passer une absence « justifiée » par n'importe quel compte. L'appel lui-même
    /// (statut, motif) reste sans permission propre, comme sur le poste. Le délai de justification n'est pas revérifié ici : un poste hors
    /// ligne pousse parfois des jours après l'action, et l'heure qu'il annonce n'est pas fiable.</summary>
    private static void VerifierJustificationPresence(
        IReadOnlyList<string>? permissionsAppelant, Presence presence, StatutJustification? justificationAvant)
    {
        if (presence.JustificationStatut == justificationAvant
            || (justificationAvant is null && presence.JustificationStatut == StatutJustification.EnAttente))
            return;

        if (!(permissionsAppelant ?? []).Contains("presence.justifier"))
            throw new DomainException(
                "Vous n'avez pas la permission nécessaire pour synchroniser la justification de cette absence. Demandez à la direction de le faire.");
    }

    private static readonly HashSet<string> TablesDesDroits = ["role", "rolepermission", "permission"];

    private static readonly HashSet<string> TablesSansModificationDepuisUnPoste = ["paiement", "recu"];

    private const string NomTableAcceptationConditions = "acceptationconditions";

    /// <summary>Acceptation des conditions d'utilisation : n'importe quel utilisateur connecté peut la pousser (aucune permission
    /// particulière, c'est l'écran de connexion qui la demande), mais seulement la SIENNE — sinon un compte pourrait faire croire
    /// qu'un collègue a accepté — et seulement en création : une acceptation ne se réécrit jamais. Le document et la version sont
    /// revérifiés ici, la création générique contournant le constructeur du domaine.</summary>
    private static void ValiderAcceptationConditions(PousserChangementsCommand request, ChangementEntrantDto changement)
    {
        if (changement.TypeOperation != "Creation")
            throw new DomainException("Une acceptation des conditions d'utilisation ne peut pas être modifiée.");

        if (request.UtilisateurId is not { } utilisateurQuiPousse || utilisateurQuiPousse == Guid.Empty
            || !changement.Champs.TryGetValue(nameof(AcceptationConditions.UtilisateurId), out var elementUtilisateur)
            || elementUtilisateur.ValueKind != JsonValueKind.String
            || !elementUtilisateur.TryGetGuid(out var utilisateurLigne)
            || utilisateurLigne != utilisateurQuiPousse)
        {
            throw new DomainException(MotifsRejetSynchronisation.AcceptationDUnAutreUtilisateur);
        }

        var document = LireTexte(changement.Champs, nameof(AcceptationConditions.Document));
        var version = LireTexte(changement.Champs, nameof(AcceptationConditions.Version));
        if (!DocumentsLegaux.EstConnu(document) || string.IsNullOrWhiteSpace(version) || version.Length > DocumentsLegaux.LongueurMaxVersion)
            throw new DomainException("Acceptation des conditions d'utilisation invalide (document ou version).");
    }

    private static string? LireTexte(IReadOnlyDictionary<string, JsonElement> champs, string nom) =>
        champs.TryGetValue(nom, out var element) && element.ValueKind == JsonValueKind.String ? element.GetString() : null;

    private void AjouterAuditAcceptationConditions(
        PousserChangementsCommand request, ChangementEntrantDto changement, IReadOnlyDictionary<string, JsonElement> champs, DateTime maintenant)
    {
        if (changement.NomTable != NomTableAcceptationConditions || request.UtilisateurId is not { } utilisateurId)
            return;

        var nouvellesValeurs = JsonSerializer.Serialize(new
        {
            Document = LireTexte(champs, nameof(AcceptationConditions.Document)),
            Version = LireTexte(champs, nameof(AcceptationConditions.Version)),
        });
        _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
            request.EtablissementId, utilisateurId, ActionsAudit.AcceptationConditions, maintenant,
            ModulesAudit.Utilisateur, nameof(Utilisateur), utilisateurId, null, nouvellesValeurs));
    }

    /// <summary>
    /// Angle mort de la synchro : un paiement/reçu saisi hors ligne contourne
    /// CreerPaiementHandler (seul endroit qui journalise habituellement une
    /// création de paiement) et arrive ici comme n'importe quelle création
    /// générique. Sans cet ajout, le journal d'audit donnerait l'impression de
    /// couvrir tous les paiements alors qu'il ignorerait ceux saisis hors
    /// ligne. Utilisateur : EnregistrePar/EmisPar de la ligne poussée s'il est
    /// un Guid valide non vide, sinon l'utilisateur qui pousse
    /// (request.UtilisateurId), sinon aucune entrée (jamais d'échec de la
    /// création pour autant).
    /// </summary>
    private void AjouterAuditPaiementOuRecuPousse(
        PousserChangementsCommand request,
        ChangementEntrantDto changement,
        IReadOnlyDictionary<string, JsonElement> champs,
        DateTime maintenant)
    {
        string module;
        string typeEntite;
        string champUtilisateur;

        switch (changement.NomTable)
        {
            case "paiement":
                module = ModulesAudit.Paiement;
                typeEntite = nameof(Paiement);
                champUtilisateur = nameof(Paiement.EnregistrePar);
                break;
            case "recu":
                module = ModulesAudit.Recu;
                typeEntite = nameof(Recu);
                champUtilisateur = nameof(Recu.EmisPar);
                break;
            default:
                return;
        }

        Guid? utilisateurAudit = null;
        if (champs.TryGetValue(champUtilisateur, out var elementUtilisateur)
            && elementUtilisateur.ValueKind == JsonValueKind.String
            && elementUtilisateur.TryGetGuid(out var utilisateurLigne)
            && utilisateurLigne != Guid.Empty)
        {
            utilisateurAudit = utilisateurLigne;
        }
        else if (request.UtilisateurId is { } utilisateurRequete && utilisateurRequete != Guid.Empty)
        {
            utilisateurAudit = utilisateurRequete;
        }

        if (utilisateurAudit is null)
        {
            return;
        }

        Guid? eleveId = champs.TryGetValue(nameof(Paiement.EleveId), out var elementEleveId)
            && elementEleveId.ValueKind == JsonValueKind.String
            && elementEleveId.TryGetGuid(out var idEleve)
                ? idEleve
                : null;
        decimal? montant = champs.TryGetValue(nameof(Paiement.Montant), out var elementMontant)
            && elementMontant.ValueKind == JsonValueKind.Number
            && elementMontant.TryGetDecimal(out var valeurMontant)
                ? valeurMontant
                : null;

        var nouvellesValeurs = JsonSerializer.Serialize(new { Montant = montant, EleveId = eleveId });

        _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
            request.EtablissementId, utilisateurAudit.Value, ActionsAudit.Creation, maintenant,
            module, typeEntite, changement.EnregistrementId, null, nouvellesValeurs));
    }

    /// <summary>
    /// Création : l'établissement d'une entité qui en exige un ne vient JAMAIS
    /// de la charge utile du client — sinon un client authentifié pour
    /// l'établissement X créerait des lignes chez Y. Si le client a bien
    /// déclaré SON établissement, on laisse sa charge utile intacte (la
    /// réhorodater rendrait l'entité "modifiée" au prochain pull côté client et
    /// déclencherait un aller-retour de synchronisation pour rien) ; sinon on
    /// impose <paramref name="etablissementId"/> avec l'horodatage courant,
    /// pour que la fusion voie cet écrasement comme la valeur la plus récente.
    /// Une entité hybride (IEntiteHybrideEtablissement) voit sa création
    /// forcée exactement comme une EntiteEtablissement : seules les entités
    /// véritablement sans établissement (Permission, et Role/RolePermission
    /// qui n'implémentent pas IEntiteHybrideEtablissement) passent
    /// inchangées.
    /// </summary>
    private static (IReadOnlyDictionary<string, JsonElement> Champs, IReadOnlyDictionary<string, DateTime> Horodatages)
        ForcerEtablissement(
            Type typeEntite,
            IReadOnlyDictionary<string, JsonElement> champs,
            IReadOnlyDictionary<string, DateTime> horodatages,
            Guid etablissementId,
            DateTime maintenant)
    {
        var aUnEtablissement =
            typeof(EntiteEtablissement).IsAssignableFrom(typeEntite)
            || typeof(IEntiteHybrideEtablissement).IsAssignableFrom(typeEntite);

        if (!aUnEtablissement
            || (horodatages.ContainsKey(NomChampEtablissement)
                && EstEtablissement(champs, etablissementId)))
        {
            return (champs, horodatages);
        }

        var champsForces = new Dictionary<string, JsonElement>(champs)
        {
            [NomChampEtablissement] = JsonSerializer.SerializeToElement(etablissementId),
        };
        var horodatagesForces = new Dictionary<string, DateTime>(horodatages)
        {
            [NomChampEtablissement] = maintenant,
        };

        return (champsForces, horodatagesForces);
    }

    /// <summary>
    /// Modification : un client ne réaffecte pas une ligne à un autre
    /// établissement en poussant le champ EtablissementId. Si la valeur
    /// poussée est bien la sienne, rien à faire ; sinon le champ est
    /// simplement retiré de la fusion (le retirer plutôt que l'écraser évite
    /// de faire avancer l'horodatage serveur d'un champ inchangé).
    /// </summary>
    private static (IReadOnlyDictionary<string, JsonElement> Champs, IReadOnlyDictionary<string, DateTime> Horodatages)
        EcarterEtablissementUsurpe(
            IReadOnlyDictionary<string, JsonElement> champs,
            IReadOnlyDictionary<string, DateTime> horodatages,
            Guid etablissementId)
    {
        if (!champs.ContainsKey(NomChampEtablissement) || EstEtablissement(champs, etablissementId))
        {
            return (champs, horodatages);
        }

        var champsFiltres = new Dictionary<string, JsonElement>(champs);
        champsFiltres.Remove(NomChampEtablissement);
        var horodatagesFiltres = new Dictionary<string, DateTime>(horodatages);
        horodatagesFiltres.Remove(NomChampEtablissement);

        return (champsFiltres, horodatagesFiltres);
    }

    private static bool EstEtablissement(IReadOnlyDictionary<string, JsonElement> champs, Guid etablissementId) =>
        champs.TryGetValue(NomChampEtablissement, out var revendique)
        && revendique.ValueKind == JsonValueKind.String
        && revendique.TryGetGuid(out var valeur)
        && valeur == etablissementId;
}
