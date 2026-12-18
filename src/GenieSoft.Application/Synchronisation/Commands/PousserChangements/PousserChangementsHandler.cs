using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Utilisateurs;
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
            // Code de l'école dans le lien des cartes (RAPPORT.md §231) : unique, donné par le serveur, imprimé dans chaque QR.
            nameof(Etablissement.CodeEcoleCarte),
            // Matricules (RAPPORT.md §139) : posé par le serveur à la première plage attribuée ; un poste qui le retirerait rouvrirait la saisie manuelle.
            nameof(Etablissement.MatriculeAutomatiqueVerrouille),
        },
        // Compte lié à la fiche (RAPPORT.md §143) : posé par le serveur à la création du compte. Un poste qui le changerait prendrait le
        // périmètre d'un autre enseignant.
        ["enseignant"] = new[] { nameof(Enseignant.UtilisateurId) },
        // Finances, Travail 1a : le payé, le solde et le statut se recalculent à partir des paiements valides (RecalculerEcheanciersAsync).
        // Un poste qui les pousserait écraserait l'encaissement d'un autre poste.
        // Travail 12a : le statut d'une année (ouverte, clôturée) ne change que par les actions dédiées du serveur.
        ["anneescolaire"] = new[] { nameof(AnneeScolaire.Statut), nameof(AnneeScolaire.RouverteLe) },
        ["echeancier"] = new[] { nameof(Echeancier.MontantPaye), nameof(Echeancier.Solde), nameof(Echeancier.Statut),
            nameof(Echeancier.EtatChangeLe), nameof(Echeancier.EtatChangePar) },
    };

    /// <summary>AUDIT Y10 : champs de base que le serveur seul pose, sur toutes les tables. L'archivage passe par EstSupprime ;
    /// sa date et son auteur sont posés par <see cref="PoserTraceArchivage"/>.</summary>
    private static readonly string[] ChampsDeBase =
    [
        nameof(EntiteBase.Id), nameof(EntiteBase.DateCreation), nameof(EntiteBase.DateModification),
        nameof(EntiteBase.SupprimeLe), nameof(EntiteBase.SupprimeParId),
    ];

    private static (IReadOnlyDictionary<string, JsonElement> Champs, IReadOnlyDictionary<string, DateTime> Horodatages)
        EcarterChampsServeurAuthoritatifs(
            string nomTable,
            IReadOnlyDictionary<string, JsonElement> champs,
            IReadOnlyDictionary<string, DateTime> horodatages)
    {
        var champsProteges = ChampsServeurAuthoritatifsParTable.TryGetValue(nomTable, out var propres)
            ? [.. ChampsDeBase, .. propres]
            : ChampsDeBase;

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
    private readonly IUtilisateurRoleRepository? _utilisateurRoles;
    private readonly IRoleRepository? _roles;
    private readonly IEnseignantRepository? _enseignants;
    private readonly IAffectationEnseignantRepository? _affectations;
    private readonly IEnseignantMatiereRepository? _enseignantsMatieres;
    private readonly List<EntiteBase> _creesDansCetteRequete = [];
    private readonly IInscriptionRepository? _inscriptions;
    private readonly IControleReferencesEtablissement? _references;
    private readonly IEtablissementRepository? _etablissements;
    private readonly IDepenseRepository? _depenses;
    private readonly IPeriodeEdtRepository? _periodesEdt;
    private readonly IAnneeScolaireRepository? _anneesScolaires;
    private readonly IEleveRepository? _eleves;
    private readonly IClasseRepository? _classes;
    private readonly IEcheancierRepository? _echeanciers;
    private readonly IPaiementRepository? _paiements;
    private readonly IGrilleTarifaireRepository? _grilles;
    private readonly IEtablissementTypeEnseignementActifRepository? _typesEnseignement;
    private readonly HashSet<Guid> _echeanciersARecalculer = new();
    private IReadOnlyList<Inscription>? _inscriptionsEtablissement;
    private bool _perimetreCalcule;
    private PerimetreEnseignant? _perimetre;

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
        IPhotosElevesRepository? photosEleves = null,
        IUtilisateurRoleRepository? utilisateurRoles = null,
        IRoleRepository? roles = null,
        IEnseignantRepository? enseignants = null,
        IAffectationEnseignantRepository? affectations = null,
        IInscriptionRepository? inscriptions = null,
        IControleReferencesEtablissement? references = null,
        IEtablissementRepository? etablissements = null,
        IDepenseRepository? depenses = null,
        IPeriodeEdtRepository? periodesEdt = null,
        IAnneeScolaireRepository? anneesScolaires = null,
        IEcheancierRepository? echeanciers = null,
        IPaiementRepository? paiements = null,
        IGrilleTarifaireRepository? grilles = null,
        IEtablissementTypeEnseignementActifRepository? typesEnseignement = null,
        IEnseignantMatiereRepository? enseignantsMatieres = null,
        IEleveRepository? eleves = null,
        IClasseRepository? classes = null)
    {
        _classes = classes;
        _eleves = eleves;
        _enseignantsMatieres = enseignantsMatieres;
        _typesEnseignement = typesEnseignement;
        _grilles = grilles;
        _paiements = paiements;
        _anneesScolaires = anneesScolaires;
        _echeanciers = echeanciers;
        _periodesEdt = periodesEdt;
        _etablissements = etablissements;
        _depenses = depenses;
        _references = references;
        _inscriptions = inscriptions;
        _utilisateurRoles = utilisateurRoles;
        _roles = roles;
        _enseignants = enseignants;
        _affectations = affectations;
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
                await RecalculerEcheanciersAsync(request.EtablissementId, ct);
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
                await RecalculerEcheanciersAsync(request.EtablissementId, ct);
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
                _echeanciersARecalculer.Clear();
            }
        }

        return resultats;
    }

    /// <summary>Revalide une carte scolaire poussée (RAPPORT.md §127.6-D, lot 2) : une carte qui n'est plus valable ne change plus de statut,
    /// et un élève n'a qu'une carte valable par année, même quand deux postes hors ligne en ont établi une chacun.</summary>
    private async Task VerifierCarteScolaireAsync(CarteScolaire carte, StatutCarteScolaire? statutAvant, CancellationToken ct, string? codeAvant = null)
    {
        if (statutAvant is { } avant && avant != StatutCarteScolaire.Valable && carte.Statut != avant)
        {
            throw new DomainException($"La carte n° {carte.Numero} n'est plus valable : elle ne peut plus changer de statut.");
        }

        // §231 : le code est imprimé sur la carte et dans son QR ; le changer ferait passer une autre carte pour celle-ci.
        if (statutAvant is not null && carte.Code != codeAvant)
        {
            throw new DomainException($"Le code de la carte n° {carte.Numero} ne peut pas changer : il est imprimé sur la carte.");
        }

        if (statutAvant is null && carte.Code is { } code && _cartesScolaires is not null
            && await _cartesScolaires.ExisteCodeAsync(carte.EtablissementId, code, carte.Id, ct))
        {
            throw new DomainException($"Le code {code} est déjà porté par une autre carte : établissez de nouveau la carte de cet élève.");
        }

        if (statutAvant is null && _cartesScolaires is not null
            && await _cartesScolaires.ExisteNumeroAsync(carte.EtablissementId, carte.Numero, carte.Id, ct))
        {
            throw new DomainException($"Le numéro de carte {carte.Numero} est déjà utilisé par une autre carte : établissez de nouveau la carte de cet élève.");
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

    /// <summary>Un salaire mensuel ne dépasse pas le salaire prévu du mois, même quand deux postes hors ligne l'ont payé chacun.
    /// Un salaire horaire n'a pas de plafond.</summary>
    private async Task VerifierPlafondSalaireAsync(Depense depense, CancellationToken ct)
    {
        if (_depenses is null || depense.Annulee || depense.EstSupprime || depense.EnseignantId is not { } enseignantId
            || depense.MoisPaye is not { } mois || depense.CategorieDepenseId != CategorieDepense.IdSalairesEnseignants)
            return;
        if (await _registre.ObtenirParIdAsync("remunerationenseignant", enseignantId, ct) is not RemunerationEnseignant
            { Mode: ModeRemuneration.Mensuel, EstSupprime: false } remuneration || remuneration.EtablissementId != depense.EtablissementId)
            return;

        // shortcut: charge toutes les dépenses de l'école ; ajouter une requête ciblée au dépôt si le volume devient gênant.
        var dejaPaye = (await _depenses.ObtenirTousAsync(depense.EtablissementId, ct))
            .Where(d => d.Id != depense.Id && !d.Annulee && !d.EstSupprime && d.EnseignantId == enseignantId && d.MoisPaye == mois
                        && d.CategorieDepenseId == CategorieDepense.IdSalairesEnseignants)
            .Sum(d => d.Montant);
        Depense.VerifierPlafondSalaireMensuel(remuneration.Montant, dejaPaye, depense.Montant, mois, depense.Fournisseur);
    }

    /// <summary>Périodes d'emploi du temps : dans l'année scolaire, sans chevauchement dans la classe, même si deux postes hors ligne en ont
    /// créé une chacun ; un créneau appartient à une période de sa classe. La classe de l'école est vérifiée par VerifierLiensDansLEcoleAsync.</summary>
    /// <summary>RAPPORT.md §153 : un ancien poste crée un échéancier sans année scolaire. Accepté : le serveur pose l'année active de l'école,
    /// horodatée, pour que tous les postes la reçoivent au tirage. Sans année connue, la ligne reste sans année (comme avant).</summary>
    private async Task<(IReadOnlyDictionary<string, JsonElement> Champs, IReadOnlyDictionary<string, DateTime> Horodatages)> CompleterAnneeEcheancierAsync(
        string nomTable, IReadOnlyDictionary<string, JsonElement> champs, IReadOnlyDictionary<string, DateTime> horodatages,
        Guid etablissementId, DateTime maintenant, CancellationToken ct)
    {
        const string champ = nameof(Echeancier.AnneeScolaireId);
        if (nomTable != "echeancier" || _anneesScolaires is null) return (champs, horodatages);
        if (champs.TryGetValue(champ, out var valeur) && valeur.ValueKind == JsonValueKind.String && valeur.TryGetGuid(out var id) && id != Guid.Empty)
            return (champs, horodatages);

        var active = AnneeScolaire.Active(await _anneesScolaires.ObtenirToutesAsync(etablissementId, ct), maintenant);
        if (active is null) return (champs, horodatages);
        return (new Dictionary<string, JsonElement>(champs) { [champ] = JsonSerializer.SerializeToElement(active.Id) },
            new Dictionary<string, DateTime>(horodatages) { [champ] = maintenant });
    }

    /// <summary>Doublons d'échéancier rejoués à la création poussée (§89 et §152, par année depuis le §153) : deux postes hors ligne qui
    /// assignent le même frais au même élève pour la même année ne créent plus deux dettes.</summary>
    private const string CodeEcheancierCreer = "echeancier.creer";

    private static bool APermission(PousserChangementsCommand request, string code) => request.Permissions?.Contains(code) ?? false;

    /// <summary>Finances, Travail 2a : un compte qui inscrit sans pouvoir créer de frais (secrétariat) ne pousse que les frais que le moteur
    /// de facturation automatique aurait produits : obligatoire, identifiant tiré de la clé, sans réduction ni changement d'état, au montant
    /// exact du tarif du niveau de la classe où l'élève est inscrit cette année. Sinon, refus.</summary>
    private async Task VerifierFraisAutomatiqueAsync(PousserChangementsCommand request, Echeancier frais, CancellationToken ct)
    {
        const string refus = "Vous n'avez pas la permission nécessaire pour appliquer ce frais. Seuls les frais obligatoires au tarif de la classe sont appliqués à l'inscription.";
        if (_grilles is null || _inscriptions is null || _etablissements is null || frais.AnneeScolaireId is not { } anneeId)
            throw new DomainException(refus);
        var type = await _registre.ObtenirParIdAsync("typefrais", frais.TypeFraisId, ct) as TypeFrais;
        if (type is not { Obligatoire: true, EstSupprime: false } || frais.Etat != EtatEcheancier.Actif || frais.MontantReduction != 0m
            || frais.Id != Echeancier.IdentifiantPour(request.EtablissementId, frais.EleveId, type.Id, frais.PeriodeFraisId, anneeId, !type.Recurrent))
            throw new DomainException(refus);

        _inscriptionsEtablissement ??= await _inscriptions.ObtenirToutesAsync(request.EtablissementId, ct);
        var inscription = _inscriptionsEtablissement.Where(i => i.EleveId == frais.EleveId && i.AnneeScolaireId == anneeId && !i.EstSupprime)
            .OrderByDescending(i => i.DateCreation).FirstOrDefault();
        var classe = inscription is null ? null : await _registre.ObtenirParIdAsync("classe", inscription.ClasseId, ct) as Classe;
        var etablissement = await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct);
        if (classe is null || etablissement is null) throw new DomainException(refus);
        var tarif = await _grilles.ObtenirParCombinaisonAsync(request.EtablissementId, type.Id, frais.PeriodeFraisId, etablissement.Secteur,
            classe.TypeEnseignement, classe.NiveauClasseId, ct);
        if (tarif is null || tarif.EstSupprime || tarif.Montant != frais.MontantTotal) throw new DomainException(refus);
    }

    /// <summary>Travail 8 : un poste hors ligne ne peut pas faire naître un 2e type d'enseignement.</summary>
    private async Task VerifierTypeEnseignementUniqueAsync(EtablissementTypeEnseignementActif type, CancellationToken ct)
    {
        if (_typesEnseignement is null) return;
        var existants = await _typesEnseignement.ObtenirTousAsync(type.EtablissementId, ct);
        if (EtablissementTypeEnseignementActif.MotifRefus(existants, type.TypeEnseignement, ignorerId: type.Id) is { } motif)
            throw new DomainException(motif);
    }

    /// <summary>Un poste pas à jour ou resté hors ligne ne fait plus naître une 2e année du même nom ou aux dates qui chevauchent (§96).
    /// La même année créée sur deux postes porte le même identifiant : elle passe par la fusion, pas par ici.</summary>
    private async Task VerifierAnneeScolaireAsync(AnneeScolaire annee, bool creation, CancellationToken ct)
    {
        if (_anneesScolaires is null || annee.EstSupprime) return;
        var autres = ReglesAnneeScolaire.Existantes(await _anneesScolaires.ObtenirToutesAsync(annee.EtablissementId, ct)).Where(a => a.Id != annee.Id).ToList();
        if (autres.Any(a => TexteNormalise.Cle(a.Libelle) == TexteNormalise.Cle(annee.Libelle)))
            throw new DomainException($"L'année {TexteNormalise.Nettoyer(annee.Libelle)} existe déjà sur le serveur : ce changement n'a pas été envoyé. Rien n'est effacé sur ce poste.");
        ReglesAnneeScolaire.Valider(annee.Libelle, annee.DateDebut, annee.DateFin, autres,
            aujourdHui: creation ? _horloge.Maintenant : null).LeverSiInvalide();
    }

    /// <summary>RAPPORT.md §221 : deux postes hors ligne peuvent saisir le même matricule ; le second est refusé avec un message clair
    /// (sinon l'index unique le rejetait en « erreur interne »). Les élèves sans matricule ne sont jamais en conflit.</summary>
    private async Task VerifierMatriculeAsync(Eleve eleve, CancellationToken ct, string? matriculeAvant = null)
    {
        // Numérotation automatique : un matricule attribué ne se corrige pas (le poste le bloque, un poste trafiqué non). Attribuer à un élève sans matricule reste permis.
        if (matriculeAvant is not null && !string.Equals(matriculeAvant, eleve.NumeroMatricule, StringComparison.Ordinal) && _etablissements is not null
            && (await _etablissements.ObtenirParIdAsync(eleve.EtablissementId, ct))?.GenerationMatriculeAutomatique == true)
            throw new DomainException($"La numérotation des matricules est automatique : le matricule {matriculeAvant} de {eleve.Prenom} {eleve.Nom} ne se modifie pas.");
        if (_eleves is null || eleve.NumeroMatricule is not { } matricule) return;
        if (await _eleves.PorteurMatriculeAsync(eleve.EtablissementId, matricule, eleve.Id, ct) is { } porteur)
            throw new DomainException($"Le matricule {matricule} est déjà attribué à {porteur} : ce changement n'a pas été envoyé. Corrigez le matricule de {eleve.Prenom} {eleve.Nom}.");
    }

    /// <summary>§223 : une inscription poussée en modification ne fait qu'une chose, changer de classe — vers une classe de la même année
    /// (revérifié par VerifierLiensDansLEcoleAsync), pas archivée. Le reste (élève, année, type, statut, archivage) ne bouge pas.</summary>
    private async Task VerifierChangementClasseAsync(Inscription apres,
        (Guid EleveId, Guid AnneeId, TypeInscription Type, StatutInscription Statut, bool Supprime, Guid ClasseId) avant, CancellationToken ct)
    {
        if ((apres.EleveId, apres.AnneeScolaireId, apres.TypeInscription, apres.StatutInscription, apres.EstSupprime)
            != (avant.EleveId, avant.AnneeId, avant.Type, avant.Statut, avant.Supprime))
            throw new DomainException("Une inscription ne se modifie depuis un poste que pour changer l'élève de classe.");
        if (apres.ClasseId == avant.ClasseId || await _registre.ObtenirParIdAsync("classe", apres.ClasseId, ct) is not Classe cible) return;
        // §224 suite : le refus finit dans l'écran des anomalies du poste, qui ne montre qu'un identifiant : le message nomme l'élève.
        async Task<DomainException> Refus(string etat) => new DomainException(
            (await _registre.ObtenirParIdAsync("eleve", apres.EleveId, ct) is Eleve eleve ? $"{eleve.Prenom} {eleve.Nom} : la" : "La")
            + $" classe {cible.Nom} {etat}. Le changement de classe n'a pas été envoyé : ouvrez sa fiche et choisissez une autre classe.");
        if (cible.EstSupprime) throw await Refus("est archivée");

        // RAPPORT.md §224 : un autre poste a pu remplir la classe entre-temps. Même compte que le poste (ServiceChangementClasseLocal) :
        // élèves actifs inscrits dans la classe, une fois chacun.
        if (cible.Capacite is not { } capacite || _inscriptions is null || _eleves is null) return;
        var actifs = (await _eleves.ObtenirTousAsync(apres.EtablissementId, ct)).Where(e => e.Actif && !e.EstSupprime).Select(e => e.Id).ToHashSet();
        var effectif = (await _inscriptions.ObtenirToutesAsync(apres.EtablissementId, ct))
            .Where(i => i.ClasseId == cible.Id && i.Id != apres.Id && !i.EstSupprime && actifs.Contains(i.EleveId))
            .Select(i => i.EleveId).Distinct().Count();
        if (effectif >= capacite) throw await Refus($"est complète ({effectif} / {capacite})");
    }

    private async Task VerifierDoublonEcheancierAsync(Echeancier echeancier, CancellationToken ct)
    {
        if (_echeanciers is null) return;
        var type = await _registre.ObtenirParIdAsync("typefrais", echeancier.TypeFraisId, ct) as TypeFrais;
        var existants = await _echeanciers.ObtenirParEleveAsync(echeancier.EleveId, echeancier.EtablissementId, ct);
        if (Echeancier.MotifDoublon(existants, echeancier.EleveId, echeancier.TypeFraisId, echeancier.PeriodeFraisId, echeancier.AnneeScolaireId,
                type is { Recurrent: false }, ignorerId: echeancier.Id) is { } motif)
            throw new DomainException(motif);
    }

    /// <summary>Finances, Travail 1a : un échéancier, un paiement ou un reçu poussé change ce qui a été payé sur un échéancier.</summary>
    private async Task NoterEcheancierARecalculerAsync(EntiteBase entite, CancellationToken ct)
    {
        switch (entite)
        {
            case Echeancier echeancier: _echeanciersARecalculer.Add(echeancier.Id); break;
            case Paiement paiement: _echeanciersARecalculer.Add(paiement.EcheancierId); break;
            case Recu { PaiementId: { } paiementId }:
                if (await _registre.ObtenirParIdAsync("paiement", paiementId, ct) is Paiement lie) _echeanciersARecalculer.Add(lie.EcheancierId);
                break;
        }
    }

    /// <summary>Recalcule, APRÈS l'enregistrement du changement (le paiement poussé est alors en base), le payé, le solde et le statut à
    /// partir des paiements valides. Les champs sont horodatés maintenant : chaque poste adopte la valeur du serveur au prochain tirage.</summary>
    private async Task RecalculerEcheanciersAsync(Guid etablissementId, CancellationToken ct)
    {
        if (_paiements is null || _echeanciersARecalculer.Count == 0) return;
        var maintenant = _horloge.Maintenant;
        // Le changement est déjà enregistré : un échec ici ne doit pas le faire déclarer rejeté. Le prochain changement de cet
        // échéancier relance le calcul.
        try
        {
            await RecalculerAsync(etablissementId, maintenant, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _uow.AbandonnerChangements();
            // shortcut: aucune reprise automatique ; la ligne se corrige au prochain changement de l'échéancier ou de ses paiements.
            _logger?.LogWarning(ex, "Recalcul des échéanciers {Ids} échoué", string.Join(",", _echeanciersARecalculer));
        }
        finally
        {
            _echeanciersARecalculer.Clear();
        }
    }

    // shortcut: lecture puis écriture sans verrou ; deux poussées simultanées peuvent laisser un payé périmé jusqu'au changement suivant
    // de l'échéancier. Passer à un UPDATE ... SET montant_paye = (SELECT SUM ...) si cela se voit en pratique.
    private async Task RecalculerAsync(Guid etablissementId, DateTime maintenant, CancellationToken ct)
    {
        foreach (var id in _echeanciersARecalculer)
        {
            if (await _registre.ObtenirParIdAsync("echeancier", id, ct) is not Echeancier echeancier || echeancier.EtablissementId != etablissementId)
                continue;
            RecalculerEtHorodater(echeancier, await _paiements!.SommeValideParEcheancierAsync(id, etablissementId, ct), maintenant);
        }
        await _uow.EnregistrerAsync(ct);
    }

    /// <summary>Horodate le payé, le solde et le statut seulement s'ils changent : sinon chaque envoi diffuserait une ligne inchangée.</summary>
    private static void RecalculerEtHorodater(Echeancier echeancier, decimal totalPaiementsValides, DateTime maintenant)
    {
        if (!echeancier.RecalculerPaiements(totalPaiementsValides, maintenant)) return;
        var horodatages = echeancier.ObtenirHorodatagesChamps();
        horodatages[nameof(Echeancier.MontantPaye)] = maintenant;
        horodatages[nameof(Echeancier.Solde)] = maintenant;
        horodatages[nameof(Echeancier.Statut)] = maintenant;
        echeancier.DefinirHorodatagesChamps(horodatages);
    }

    /// <summary>Réduction et état d'un frais avant la fusion, pour savoir ce qu'un poste a changé.</summary>
    /// <summary>Règle commune au poste et au serveur (<see cref="DroitsFrais"/>) ; les centimes d'une réduction sont revérifiés ici
    /// seulement quand elle change.</summary>
    private static void VerifierDroitsEcheancier(PousserChangementsCommand request, Echeancier apres, TermesFrais? avant)
    {
        if (DroitsFrais.ReductionChangee(apres, avant)) Garde.FcfaEntier(apres.MontantReduction);
        var permissions = request.Permissions ?? [];
        DroitsFrais.Exiger(permissions.Contains, apres, avant);
    }

    /// <summary>Date et auteur d'un changement d'état posés par le serveur, puis horodatés pour que les postes les adoptent ; le
    /// changement est noté au journal avec l'avant et l'après.</summary>
    private void TracerEtatEcheancier(PousserChangementsCommand request, Echeancier apres, TermesFrais? avant, DateTime maintenant)
    {
        var etatChange = avant is null ? apres.Etat != EtatEcheancier.Actif : avant.Etat != apres.Etat;
        var reductionChangee = avant is null ? apres.MontantReduction > 0 : avant.Reduction != apres.MontantReduction;
        if (etatChange)
        {
            apres.TracerEtat(request.UtilisateurId, maintenant);
            var horodatages = apres.ObtenirHorodatagesChamps();
            horodatages[nameof(Echeancier.EtatChangeLe)] = maintenant;
            horodatages[nameof(Echeancier.EtatChangePar)] = maintenant;
            apres.DefinirHorodatagesChamps(horodatages);
        }
        if ((!etatChange && !reductionChangee) || request.UtilisateurId is not { } auteur || auteur == Guid.Empty) return;
        _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
            request.EtablissementId, auteur, ActionsAudit.Modification, maintenant, ModulesAudit.Echeancier, nameof(Echeancier), apres.Id,
            avant is null ? null : JsonSerializer.Serialize(new { avant.Etat, avant.MotifEtat, avant.Reduction, avant.MotifReduction }),
            JsonSerializer.Serialize(new { apres.Etat, apres.MotifEtat, Reduction = apres.MontantReduction, apres.MotifReduction })));
    }

    /// <summary>Un crédit déjà rendu ne redevient pas une dette cachée (Travail 1b) : rétablir un frais ou baisser sa réduction est refusé
    /// si l'élève a déjà été remboursé de ce qu'il avait payé dessus.</summary>
    private async Task VerifierCreditNonNegatifAsync(Guid eleveId, Guid etablissementId, CancellationToken ct)
    {
        if (_echeanciers is null || _paiements is null) return;
        if (CreditEleve.Disponible(await _echeanciers.ObtenirParEleveAsync(eleveId, etablissementId, ct),
                await _paiements.SommeRembourseeParEleveAsync(eleveId, etablissementId, ct)) < 0)
            throw new DomainException("Cet élève a déjà été remboursé de ce qu'il avait payé sur ce frais : ce changement n'est pas possible.");
    }

    /// <summary>La date limite d'un frais tombe dans son année scolaire (Travail 1d).</summary>
    private async Task VerifierEcheanceFraisAsync(EcheanceFrais echeance, CancellationToken ct)
    {
        if (await _registre.ObtenirParIdAsync("anneescolaire", echeance.AnneeScolaireId, ct) is AnneeScolaire annee)
            EcheanceFrais.VerifierDansAnnee(echeance.DateLimite, annee);
    }

    /// <summary>Le serveur connaît tous les paiements : il refuse qu'un poste qui ne les a pas encore tirés change le montant d'un frais
    /// déjà payé (la garde d'Echeancier.Modifier n'existe que sur le poste).</summary>
    private async Task VerifierMontantEcheancierPayeAsync(Echeancier echeancier, decimal montantAvant, CancellationToken ct)
    {
        if (_paiements is null || echeancier.MontantTotal == montantAvant) return;
        if (await _paiements.SommeValideParEcheancierAsync(echeancier.Id, echeancier.EtablissementId, ct) > 0m)
            throw new DomainException("Ce frais a déjà reçu un paiement : son montant ne peut plus être modifié.");
    }

    /// <summary>Travail 12a et 24d : refuse ce que le statut de l'année interdit (ReglesStatutAnnee, la même règle que le poste).</summary>
    private async Task VerifierAnneeOuverteAsync(string nomTable, EntiteBase entite, bool creation, CancellationToken ct)
    {
        var annee = entite as AnneeScolaire ?? await AnneeDeAsync(entite, profondeur: 0, ct);
        if (annee is null) return;
        IReadOnlyList<AnneeScolaire> annees = _anneesScolaires is null ? [annee] : await _anneesScolaires.ObtenirToutesAsync(annee.EtablissementId, ct);
        if (ReglesStatutAnnee.RefusPour(annee, annees, nomTable, creation, _horloge.Maintenant) is { } refus) throw new DomainException(refus);
    }

    private async Task<AnneeScolaire?> AnneeDeAsync(object entite, int profondeur, CancellationToken ct)
    {
        if (profondeur > 3) return null;
        foreach (var (propriete, tableParente) in ReglesStatutAnnee.LiensAnnee)
        {
            if (entite.GetType().GetProperty(propriete)?.GetValue(entite) is not Guid id || id == Guid.Empty) continue;
            if (tableParente is null) return await _registre.ObtenirParIdAsync("anneescolaire", id, ct) as AnneeScolaire;
            if (await _registre.ObtenirParIdAsync(tableParente, id, ct) is { } parente && await AnneeDeAsync(parente, profondeur + 1, ct) is { } annee)
                return annee;
        }
        return null;
    }

    /// <summary>Travail 23 : à la création seulement (une ligne ancienne n'est jamais rejetée), les mêmes règles que l'écran et que l'Api
    /// (CoherenceLiens). Une affectation ou une matière d'enseignant créée plus tôt dans la même requête compte, même pas encore enregistrée.</summary>
    private async Task VerifierCoherenceLiensAsync(EntiteBase entite, Guid etablissementId, CancellationToken ct)
    {
        string? refus = null;
        switch (entite)
        {
            case AffectationEnseignant { EstSupprime: false } a when _enseignantsMatieres is not null:
                if (await _registre.ObtenirParIdAsync("classe", a.ClasseId, ct) is not Classe classeA) return;
                var enseigne = (await _enseignantsMatieres.ObtenirParEnseignantAsync(a.EnseignantId, etablissementId, ct)).Concat(_creesDansCetteRequete.OfType<EnseignantMatiere>())
                    .Any(m => !m.EstSupprime && m.EnseignantId == a.EnseignantId && m.MatiereId == a.MatiereId);
                refus = CoherenceLiens.Affectation(classeA.AnneeScolaireId, a.AnneeScolaireId, classeA.Nom, enseigne,
                    await NomEnseignantAsync(a.EnseignantId, ct), await NomMatiereAsync(a.MatiereId, ct));
                break;
            case CreneauEdt { EstSupprime: false } c when _affectations is not null:
                var classeC = await _registre.ObtenirParIdAsync("classe", c.ClasseId, ct) as Classe;
                refus = CoherenceLiens.Creneau(await AffecteAsync(etablissementId, c.ClasseId, c.MatiereId, c.EnseignantId, c.AnneeScolaireId, ct),
                    classeC is null ? "cette classe" : $"la classe « {classeC.Nom} »", await NomMatiereAsync(c.MatiereId, ct), await NomEnseignantAsync(c.EnseignantId, ct));
                break;
            case Evaluation { EstSupprime: false } e when _affectations is not null:
                if (await _registre.ObtenirParIdAsync("classe", e.ClasseId, ct) is not Classe classeE
                    || await _registre.ObtenirParIdAsync("periodenotation", e.PeriodeId, ct) is not PeriodeNotation periode) return;
                refus = CoherenceLiens.Evaluation(classeE.AnneeScolaireId, periode.AnneeScolaireId, classeE.Nom,
                    await AffecteAsync(etablissementId, e.ClasseId, e.MatiereId, null, classeE.AnneeScolaireId, ct), await NomMatiereAsync(e.MatiereId, ct));
                break;
            case Inscription { EstSupprime: false } i:
                if (await _registre.ObtenirParIdAsync("classe", i.ClasseId, ct) is Classe classeI)
                    refus = CoherenceLiens.Inscription(classeI.AnneeScolaireId, i.AnneeScolaireId, classeI.Nom);
                break;
            case Classe { EstSupprime: false } classeCreee:
                refus = await RefusCycleClasseAsync(classeCreee, ct) ?? await RefusNomClasseAsync(classeCreee, ct);
                break;
        }

        if (refus is not null) throw new DomainException(refus); // son texte remonte tel quel au poste (MotifCourt)
        _creesDansCetteRequete.Add(entite);
    }

    /// <summary>La classe est dans le cycle de son niveau. Un niveau d'une autre école n'est pas jugé ici (VerifierLiensDansLEcoleAsync
    /// le refuse, sans dévoiler son nom).</summary>
    private async Task<string?> RefusCycleClasseAsync(Classe classe, CancellationToken ct) =>
        await _registre.ObtenirParIdAsync("niveauclasse", classe.NiveauClasseId, ct) is NiveauClasse niveau && niveau.EtablissementId == classe.EtablissementId
            ? CoherenceLiens.Classe(classe.Cycle, niveau.Cycle, niveau.Nom)
            : null;

    /// <summary>RAPPORT.md §237 : nom unique dans l'année, toutes écritures confondues (« 3e A » = « 3ème A »). Une classe créée
    /// plus tôt dans la même requête compte, même pas encore enregistrée.</summary>
    private async Task<string?> RefusNomClasseAsync(Classe classe, CancellationToken ct) =>
        _classes is null
            ? null
            : ReglesNomClasse.Doublon(classe.Nom, classe.AnneeScolaireId, classe.Id,
                (await _classes.ObtenirToutesAsync(classe.EtablissementId, ct)).Concat(_creesDansCetteRequete.OfType<Classe>()));

    private List<AffectationEnseignant>? _affectationsEtablissement;

    private async Task<bool> AffecteAsync(Guid etablissementId, Guid classeId, Guid matiereId, Guid? enseignantId, Guid anneeId, CancellationToken ct)
    {
        _affectationsEtablissement ??= (await _affectations!.ObtenirToutesAsync(etablissementId, ct)).ToList();
        return _affectationsEtablissement.Concat(_creesDansCetteRequete.OfType<AffectationEnseignant>())
            .Any(a => !a.EstSupprime && a.ClasseId == classeId && a.MatiereId == matiereId && a.AnneeScolaireId == anneeId && (enseignantId is null || a.EnseignantId == enseignantId));
    }

    private async Task<string> NomMatiereAsync(Guid id, CancellationToken ct) =>
        await _registre.ObtenirParIdAsync("matiere", id, ct) is Matiere m ? m.Nom : "cette matière";

    private async Task<string> NomEnseignantAsync(Guid id, CancellationToken ct) =>
        await _registre.ObtenirParIdAsync("enseignant", id, ct) is Enseignant e ? $"{e.Prenom} {e.Nom}" : "Cet enseignant";

    private async Task VerifierEmploiDuTempsAsync(EntiteBase entite, CancellationToken ct)
    {
        switch (entite)
        {
            case PeriodeEdt periode:
                PeriodeEdt.Verifier(periode.ClasseId, periode.AnneeScolaireId, periode.DateDebut, periode.DateFin, periode.Libelle);
                if (periode.EstSupprime) return;
                if (await _registre.ObtenirParIdAsync("anneescolaire", periode.AnneeScolaireId, ct) is AnneeScolaire annee)
                    PeriodeEdt.VerifierDansAnnee(periode.DateDebut, periode.DateFin, annee);
                if (_periodesEdt is not null)
                    PeriodeEdt.VerifierSansChevauchement(periode, await _periodesEdt.ObtenirParClasseAsync(periode.ClasseId, periode.EtablissementId, ct));
                break;
            case CreneauEdt { PeriodeEdtId: { } periodeId } creneau:
                CreneauEdt.VerifierPeriode(creneau, await _registre.ObtenirParIdAsync("periodeedt", periodeId, ct) as PeriodeEdt);
                break;
        }
    }

    /// <summary>Message renvoyé au poste pour un rejet. AUDIT Y13 : seules les erreurs prévues (règle métier, table non supportée,
    /// ressource introuvable, droit manquant) gardent leur texte ; une erreur interne (base, réseau) n'expose plus son message.</summary>
    private static string MotifCourt(Exception ex)
    {
        var interne = ex;
        while (interne.InnerException is not null) interne = interne.InnerException;
        var prevue = interne is DomainException or NotSupportedException
            || interne.GetType().Namespace == typeof(RessourceReferenceeIntrouvableException).Namespace;
        if (!prevue) return SchemaServeurEnRetard(interne) ? MotifsRejetSynchronisation.ServeurPasAJour : MotifErreurInterne;

        var message = interne.Message;
        return message.Length <= 300 ? message : message[..300];
    }

    public const string MotifErreurInterne = "Le serveur n'a pas pu appliquer ce changement. L'erreur est notée côté serveur : signalez-la à l'assistance, la saisie est gardée sur le poste.";

    /// <summary>Travail 7d : colonne (42703) ou table (42P01) absente, la migration du serveur n'est pas appliquée. Lu par nom de propriété :
    /// la couche Application ne dépend pas de Npgsql.</summary>
    private static bool SchemaServeurEnRetard(Exception ex) =>
        ex.GetType().GetProperty("SqlState")?.GetValue(ex) is "42703" or "42P01";

    /// <summary>Tolérance d'horloge d'un poste : au-delà, l'horodatage poussé est ramené à l'heure du serveur.</summary>
    public static readonly TimeSpan ToleranceHorlogePoste = TimeSpan.FromMinutes(5);

    /// <summary>AUDIT Y3 : un horodatage dans le futur (poste à l'heure avancée ou trafiqué) gagnait toutes les fusions suivantes
    /// et rendait le champ impossible à corriger. Il est ramené à l'heure du serveur ; le changement reste accepté.</summary>
    public static ChangementEntrantDto BornerHorodatagesFuturs(ChangementEntrantDto changement, DateTime maintenant)
    {
        var limite = maintenant + ToleranceHorlogePoste;
        if (changement.HorodatagesChamps is null || !changement.HorodatagesChamps.Values.Any(h => h > limite))
            return changement;

        var bornes = changement.HorodatagesChamps.ToDictionary(p => p.Key, p => p.Value > limite ? maintenant : p.Value);
        return changement with { HorodatagesChamps = bornes };
    }

    private async Task<ResultatChangementDto> TraiterChangementAsync(
        PousserChangementsCommand request, ChangementEntrantDto changement, CancellationToken ct)
    {
        // AUDIT Y13 : sans identifiant, l'idempotence ne protège plus contre un rejeu.
        if (changement.IdChangementClient == Guid.Empty)
            throw new DomainException("Changement sans identifiant.");

        changement = BornerHorodatagesFuturs(changement, _horloge.Maintenant);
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

        if (changement.NomTable == NomTableAcceptationConditions)
        {
            ValiderAcceptationConditions(request, changement);
        }

        // Droits par table et par opération (DroitsPoussee) : rôles, paiements, et chaque table de la liste.
        DroitsPoussee.Exiger(request.Permissions, changement.NomTable, changement.TypeOperation);

        if (await _changementsServeur.ExisteAvecIdChangementClientAsync(request.EtablissementId, changement.IdChangementClient, ct))
        {
            return new ResultatChangementDto(changement.IdChangementClient, "Applique", null);
        }

        var maintenant = _horloge.Maintenant;
        string statut;
        Guid? journalConflitId = null;

        var entiteExistante = changement.TypeOperation == "Creation"
            ? await _registre.ObtenirParIdAsync(changement.NomTable, changement.EnregistrementId, ct)
            : null;
        // Finances, Travail 1a : deux postes fabriquent le même identifiant pour le même frais ; la seconde création se fusionne champ
        // par champ comme une modification, au lieu d'être ignorée en silence.
        // Même règle pour la date limite, la classe exclue et l'année scolaire, elles aussi à identifiant tiré de la clé. Fusionner, c'est modifier : le
        // droit de modification est exigé en plus.
        var creationFusionnee = entiteExistante is EntiteEtablissement { } dejaLa && dejaLa.EtablissementId == request.EtablissementId
            && entiteExistante is Echeancier or EcheanceFrais or ClasseExclueFrais or AnneeScolaire;
        // Finances, Travail 2a : le même frais automatique appliqué par deux postes. Sans droit de modifier les frais (secrétariat), la
        // seconde création est reconnue et ignorée : la ligne du serveur reste, rien n'est écrasé.
        if (creationFusionnee && entiteExistante is Echeancier && !APermission(request, CodeEcheancierCreer))
            return new ResultatChangementDto(changement.IdChangementClient, "Applique", null);
        if (creationFusionnee) DroitsPoussee.Exiger(request.Permissions, changement.NomTable, "Modification");

        if (changement.TypeOperation == "Creation" && !creationFusionnee)
        {
            if (entiteExistante is null)
            {
                var (champs, horodatages) = ForcerEtablissement(
                    typeEntite, changement.Champs, changement.HorodatagesChamps, request.EtablissementId, maintenant);
                (champs, horodatages) = EcarterChampsServeurAuthoritatifs(changement.NomTable, champs, horodatages);
                (champs, horodatages) = await CompleterAnneeEcheancierAsync(changement.NomTable, champs, horodatages, request.EtablissementId, maintenant, ct);

                var nouvelleEntite = FusionChampsHelper.CreerEtAppliquer(
                    typeEntite, changement.EnregistrementId, champs, horodatages);
                if (nouvelleEntite is CarteScolaire carte) await VerifierCarteScolaireAsync(carte, null, ct);
                if (nouvelleEntite is VisuelOfficiel visuel) await VerifierVisuelOfficielAsync(visuel, creation: true, ct);
                if (nouvelleEntite is PhotoEleve photo) await VerifierPhotoEleveAsync(photo, creation: true, ct);
                if (nouvelleEntite is Presence presenceCreee) VerifierJustificationPresence(request.Permissions, presenceCreee, justificationAvant: null);
                if (nouvelleEntite is Evaluation evaluationCreee) VerifierCycleEvaluation(request.Permissions, evaluationCreee, avant: null);
                if (nouvelleEntite is Note noteCreee) await VerifierNoteModifiableAsync(request.Permissions, noteCreee, ct);
                PoserTraceArchivage(nouvelleEntite, request.UtilisateurId, maintenant);
                VerifierReglesMetier(nouvelleEntite);
                await VerifierNoteConduiteAsync(request, nouvelleEntite, ct);
                if (nouvelleEntite is Depense depenseCreee) await VerifierPlafondSalaireAsync(depenseCreee, ct);
                if (nouvelleEntite is EcheanceFrais echeanceFraisCreee) await VerifierEcheanceFraisAsync(echeanceFraisCreee, ct);
                if (nouvelleEntite is EtablissementTypeEnseignementActif typeCree) await VerifierTypeEnseignementUniqueAsync(typeCree, ct);
                if (nouvelleEntite is AnneeScolaire anneeCreee) await VerifierAnneeScolaireAsync(anneeCreee, creation: true, ct);
                if (nouvelleEntite is Eleve eleveCree) await VerifierMatriculeAsync(eleveCree, ct);
                if (nouvelleEntite is Echeancier echeancierCree)
                {
                    Garde.FcfaEntier(echeancierCree.MontantTotal);
                    if (!APermission(request, CodeEcheancierCreer)) await VerifierFraisAutomatiqueAsync(request, echeancierCree, ct);
                    VerifierDroitsEcheancier(request, echeancierCree, avant: null);
                    TracerEtatEcheancier(request, echeancierCree, avant: null, maintenant);
                    await VerifierDoublonEcheancierAsync(echeancierCree, ct);
                    RecalculerEtHorodater(echeancierCree, 0m, maintenant); // le solde poussé est écarté : la ligne naît à son net
                }
                await VerifierEmploiDuTempsAsync(nouvelleEntite, ct);
                await VerifierCoherenceLiensAsync(nouvelleEntite, request.EtablissementId, ct);
                await VerifierAnneeOuverteAsync(changement.NomTable, nouvelleEntite, creation: true, ct);
                await VerifierAuteurDansLEcoleAsync(request, nouvelleEntite, ct);
                await VerifierPerimetreEnseignantAsync(request, nouvelleEntite, ct);
                await VerifierLiensDansLEcoleAsync(request, changement.NomTable, nouvelleEntite, ct);
                _registre.Ajouter(nouvelleEntite);
                _uow.EntitesSynchroniseesEnCours.Add(nouvelleEntite);
                await NoterEcheancierARecalculerAsync(nouvelleEntite, ct);

                AjouterAuditPaiementOuRecuPousse(request, changement, champs, maintenant);
                AjouterAuditAcceptationConditions(request, changement, champs, maintenant);
            }
            else if (EntiteEtablissementHelper.ObtenirEtablissementId(entiteExistante) is { } etablissementExistant
                     && etablissementExistant != request.EtablissementId)
            {
                // AUDIT Y1 : une « création » qui reprend l'identifiant d'une fiche d'une autre école était répondue « Applique »,
                // puis journalisée dans l'école de l'appelant, qui recevait la fiche complète au tirage. Même réponse qu'« introuvable ».
                throw new RessourceReferenceeIntrouvableException(changement.NomTable);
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
            (champsModification, horodatagesModification) = GarderStatutActifSeul(
                request.Permissions, changement.NomTable, champsModification, horodatagesModification);

            // Travail 12a : ni avant (on ne sort pas une ligne d'une année clôturée), ni après (on n'en fait pas entrer).
            await VerifierAnneeOuverteAsync(changement.NomTable, entite, creation: false, ct);
            // Périmètre vérifié avant la fusion (la ligne existante) et après (la ligne obtenue) : on ne déplace pas une note vers sa classe.
            await VerifierPerimetreEnseignantAsync(request, entite, ct);
            if (entite is Note noteAvant) await VerifierNoteModifiableAsync(request.Permissions, noteAvant, ct);
            var statutCarteAvant = (entite as CarteScolaire)?.Statut;
            var codeCarteAvant = (entite as CarteScolaire)?.Code;
            var matriculeAvant = (entite as Eleve)?.NumeroMatricule;
            var classeAvant = entite is Classe cl0 ? (cl0.Cycle, cl0.NiveauClasseId) : default;
            var nomClasseAvant = entite is Classe cl1 ? (ReglesNomClasse.Cle(cl1.Nom), cl1.AnneeScolaireId, cl1.EstSupprime) : default;
            var inscriptionAvant = entite is Inscription ins0 ? (ins0.EleveId, ins0.AnneeScolaireId, ins0.TypeInscription, ins0.StatutInscription, ins0.EstSupprime, ins0.ClasseId) : default;
            var justificationAvant = (entite as Presence)?.JustificationStatut;
            var evaluationAvant = entite is Evaluation evaluationExistante ? EtatEvaluation.De(evaluationExistante) : null;
            var montantEcheancierAvant = (entite as Echeancier)?.MontantTotal;
            var echeancierAvant = entite is Echeancier ech ? TermesFrais.De(ech) : null;
            var creditEcheancierAvant = (entite as Echeancier)?.Credit;
            var archiveAvant = entite.EstSupprime;
            var recuAvant = entite is Recu r0 ? (r0.NumeroRecu, r0.EleveId, r0.PaiementId, r0.Montant, r0.DateEmission, r0.Annule) : default;
            var resultatFusion = FusionChampsHelper.AppliquerChangement(entite, champsModification, horodatagesModification);
            if (entite is CarteScolaire carteModifiee) await VerifierCarteScolaireAsync(carteModifiee, statutCarteAvant, ct, codeCarteAvant);
            if (entite is VisuelOfficiel visuelModifie) await VerifierVisuelOfficielAsync(visuelModifie, creation: false, ct);
            if (entite is PhotoEleve photoModifiee) await VerifierPhotoEleveAsync(photoModifiee, creation: false, ct);
            if (entite is Etablissement etablissementModifie) VerifierNumerotationMatricule(etablissementModifie);
            if (entite is Presence presenceModifiee) VerifierJustificationPresence(request.Permissions, presenceModifiee, justificationAvant);
            if (entite is Evaluation evaluationModifiee)
            {
                VerifierCycleEvaluation(request.Permissions, evaluationModifiee, evaluationAvant);
                AjouterAuditEvaluationOfficielle(request, evaluationModifiee, evaluationAvant, maintenant);
            }
            if (entite is Note noteModifiee) await VerifierNoteModifiableAsync(request.Permissions, noteModifiee, ct);
            PoserTraceArchivage(entite, request.UtilisateurId, maintenant);
            VerifierReglesMetier(entite);
            await VerifierNoteConduiteAsync(request, entite, ct);
            if (entite is Depense depenseModifiee) await VerifierPlafondSalaireAsync(depenseModifiee, ct);
            if (entite is Recu recuModifie) VerifierAnnulationRecu(recuModifie, recuAvant);
            if (entite is Echeancier echeancierModifie)
            {
                await VerifierMontantEcheancierPayeAsync(echeancierModifie, montantEcheancierAvant!.Value, ct);
                if (echeancierModifie.MontantTotal != montantEcheancierAvant) Garde.FcfaEntier(echeancierModifie.MontantTotal);
                if (!archiveAvant && echeancierModifie.EstSupprime && echeancierModifie.MontantPaye > 0)
                    throw new DomainException("Ce frais a déjà reçu un paiement : annulez-le plutôt que de le supprimer.");
                if (echeancierModifie.Credit < creditEcheancierAvant) await VerifierCreditNonNegatifAsync(echeancierModifie.EleveId, echeancierModifie.EtablissementId, ct);
                VerifierDroitsEcheancier(request, echeancierModifie, echeancierAvant);
                TracerEtatEcheancier(request, echeancierModifie, echeancierAvant, maintenant);
            }
            if (entite is EcheanceFrais echeanceFraisModifiee) await VerifierEcheanceFraisAsync(echeanceFraisModifiee, ct);
            if (entite is AnneeScolaire anneeModifiee) await VerifierAnneeScolaireAsync(anneeModifiee, creation: false, ct);
            if (entite is Eleve eleveModifie) await VerifierMatriculeAsync(eleveModifie, ct, matriculeAvant);
            // Seulement si le cycle ou le niveau change : une ancienne classe mal rangée reste modifiable, et se corrige ainsi.
            if (entite is Classe classeModifiee && (classeModifiee.Cycle, classeModifiee.NiveauClasseId) != classeAvant
                && await RefusCycleClasseAsync(classeModifiee, ct) is { } refusCycle)
                throw new DomainException(refusCycle);
            // Seulement si le nom, l'année ou l'archivage change (réactivation comprise) : deux anciennes classes en double restent modifiables.
            if (entite is Classe classeRenommee && !classeRenommee.EstSupprime
                && (ReglesNomClasse.Cle(classeRenommee.Nom), classeRenommee.AnneeScolaireId, classeRenommee.EstSupprime) != nomClasseAvant
                && await RefusNomClasseAsync(classeRenommee, ct) is { } refusNom)
                throw new DomainException(refusNom);
            if (entite is Inscription inscriptionModifiee) await VerifierChangementClasseAsync(inscriptionModifiee, inscriptionAvant, ct);
            await VerifierEmploiDuTempsAsync(entite, ct);
            await VerifierAnneeOuverteAsync(changement.NomTable, entite, creation: false, ct);
            await VerifierAuteurDansLEcoleAsync(request, entite, ct);
            await VerifierPerimetreEnseignantAsync(request, entite, ct);
            await VerifierLiensDansLEcoleAsync(request, changement.NomTable, entite, ct);
            _uow.EntitesSynchroniseesEnCours.Add(entite);
            await NoterEcheancierARecalculerAsync(entite, ct);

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

        var typeOperationJournal = changement.TypeOperation == "Creation" && !creationFusionnee ? "Creation" : "Modification";
        _changementsServeur.Ajouter(new ChangementServeur(
            request.EtablissementId, changement.NomTable, changement.EnregistrementId, typeOperationJournal,
            changement.IdChangementClient, maintenant));

        return new ResultatChangementDto(changement.IdChangementClient, statut, journalConflitId);

    }

    /// <summary>Audit de sécurité d'avant le pilote (2026-10-30, S-1) : la ligne est rangée dans l'école du jeton, mais ses liens viennent du
    /// poste. Sans ce contrôle, l'école A inscrivait dans ses propres données l'élève et la classe de l'école B. Vérifié à la création et
    /// après la fusion d'une modification. Même réponse que « introuvable » : on ne révèle pas que la fiche existe ailleurs.</summary>
    private async Task VerifierLiensDansLEcoleAsync(PousserChangementsCommand request, string nomTable, EntiteBase entite, CancellationToken ct)
    {
        if (_references is null) return;
        if (await _references.TrouverLienVersUneAutreEcoleAsync(entite, request.EtablissementId, ct) is { } fiche)
        {
            _logger?.LogWarning("Lien vers une autre école refusé : {NomTable} → {Fiche} (établissement {EtablissementId})", nomTable, fiche, request.EtablissementId);
            throw new RessourceReferenceeIntrouvableException(fiche);
        }
    }

    /// <summary>Périmètre d'un compte Enseignant (RAPPORT.md §147) : la fusion générique contourne les services du poste, donc une note, une
    /// évaluation ou une présence poussée est revérifiée ici contre ses affectations, lues sur le serveur et jamais dans la charge utile.</summary>
    /// <summary>AUDIT Y10 : date et auteur de l'archivage posés par le serveur, plus jamais lus dans la charge utile.</summary>
    private static void PoserTraceArchivage(EntiteBase entite, Guid? utilisateurId, DateTime maintenant)
    {
        if (entite.EstSupprime == entite.SupprimeLe.HasValue) return;
        typeof(EntiteBase).GetProperty(nameof(EntiteBase.SupprimeLe))!.SetValue(entite, entite.EstSupprime ? maintenant : null);
        typeof(EntiteBase).GetProperty(nameof(EntiteBase.SupprimeParId))!.SetValue(entite, entite.EstSupprime ? utilisateurId : null);
    }

    /// <summary>AUDIT Y7 : la fusion par réflexion contourne les constructeurs ; on rejoue ici les règles qu'un poste trafiqué pourrait
    /// contourner. Montants strictement positifs, valeurs d'énumération connues.</summary>
    /// <summary>« enseignant.desactiver » autorise une Modification de la table (archiver, réactiver) : sans « enseignant.modifier »,
    /// seul le statut actif est appliqué, jamais le profil ni le numéro de carte d'identité.</summary>
    private static (IReadOnlyDictionary<string, JsonElement> Champs, IReadOnlyDictionary<string, DateTime> Horodatages) GarderStatutActifSeul(
        IReadOnlyList<string>? permissions, string nomTable,
        IReadOnlyDictionary<string, JsonElement> champs, IReadOnlyDictionary<string, DateTime> horodatages)
    {
        if (nomTable != "enseignant" || permissions is null || permissions.Contains("enseignant.modifier")) return (champs, horodatages);

        return (champs.Where(c => c.Key == nameof(Enseignant.Actif)).ToDictionary(),
            horodatages.Where(h => h.Key == nameof(Enseignant.Actif)).ToDictionary());
    }

    private static void VerifierReglesMetier(EntiteBase entite)
    {
        switch (entite)
        {
            case Enseignant { NumeroCarteIdentite.Length: > 50 }:
                throw new DomainException("Le numéro de carte d'identité de l'enseignant ne doit pas dépasser 50 caractères.");
            case Enseignant enseignant:
                Enseignant.VerifierAnneesExperience(enseignant.AnneesExperience);
                break;
            case Paiement { Montant: <= 0 }:
                throw new DomainException("Le montant du paiement doit être supérieur à zéro.");
            case Recu { Montant: <= 0 }:
                throw new DomainException("Le montant du reçu doit être supérieur à zéro.");
            case Echeancier echeancier:
                Echeancier.VerifierRegles(echeancier);
                break;
            case RemunerationEnseignant remuneration:
                RemunerationEnseignant.Verifier(remuneration.Id, remuneration.EnseignantId, remuneration.Mode, remuneration.Montant);
                break;
            case Depense depense:
                Depense.VerifierSalaire(depense.CategorieDepenseId, depense.EnseignantId, depense.MoisPaye, depense.NombreHeures);
                break;
            case Etablissement etablissement:
                ReglesParametresAcademiques.ValiderNoteConduiteParDefaut(etablissement.NoteConduiteParDefaut).LeverSiInvalide();
                ReglesParametresAcademiques.ValiderCoefficientConduite(etablissement.CoefficientConduite).LeverSiInvalide();
                break;
        }

        foreach (var propriete in entite.GetType().GetProperties())
        {
            var type = Nullable.GetUnderlyingType(propriete.PropertyType) ?? propriete.PropertyType;
            if (!type.IsEnum || type.IsDefined(typeof(FlagsAttribute), false)) continue;
            if (propriete.GetValue(entite) is { } valeur && !Enum.IsDefined(type, valeur))
                throw new DomainException($"Valeur inconnue pour {propriete.Name}.");
        }
    }

    /// <summary>Note de conduite d'une décision du conseil (spec 2026-11-06) : rejouée avec le défaut de l'école, lu sur le serveur. Sans dépôt
    /// d'établissement, aucun défaut n'est connu et toute note est refusée.</summary>
    private async Task VerifierNoteConduiteAsync(PousserChangementsCommand request, EntiteBase entite, CancellationToken ct)
    {
        if (entite is not DecisionConseilClasse { NoteConduite: not null } decision)
            return;

        var defaut = _etablissements is null ? null : (await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct))?.NoteConduiteParDefaut;
        ReglesConseilClasse.ValiderNoteConduite(decision.NoteConduite, decision.MotifConduite, defaut).LeverSiInvalide();
    }

    /// <summary>AUDIT Y8 : l'auteur déclaré d'une ligne du journal, d'un paiement ou d'un reçu doit être un compte de l'école. Le poste
    /// partagé pousse aussi les saisies hors ligne d'autres comptes (Y11) : on ne peut pas encore exiger le compte connecté.</summary>
    private async Task VerifierAuteurDansLEcoleAsync(PousserChangementsCommand request, EntiteBase entite, CancellationToken ct)
    {
        Guid? auteur = entite switch
        {
            Domain.Entities.JournalAudit journal => journal.UtilisateurId,
            Paiement paiement => paiement.EnregistrePar,
            Recu recu => recu.EmisPar,
            _ => null,
        };
        if (auteur is not { } auteurId) return;

        if (await _registre.ObtenirParIdAsync("utilisateur", auteurId, ct) is not Utilisateur compte || compte.EtablissementId != request.EtablissementId)
            throw new RessourceReferenceeIntrouvableException("utilisateur");
    }

    private async Task VerifierPerimetreEnseignantAsync(PousserChangementsCommand request, object entite, CancellationToken ct)
    {
        if (entite is not (Note or Evaluation or Presence or AppreciationMatiere or HistoriquePresence or JournalAuditNotes)) return;
        if (await ObtenirPerimetreAsync(request, ct) is not { } perimetre) return;

        switch (entite)
        {
            case Presence presence when !perimetre.PeutVoirClasse(presence.ClasseId):
                throw new DomainException(PerimetreEnseignant.MessageHorsPerimetre);
            case Evaluation evaluation when !perimetre.PeutNoter(evaluation.ClasseId, evaluation.MatiereId):
                throw new DomainException(PerimetreEnseignant.MessageHorsCours);
            case Note note:
                var evaluationNote = await _registre.ObtenirParIdAsync("evaluation", note.EvaluationId, ct) as Evaluation;
                if (evaluationNote is null || !perimetre.PeutNoter(evaluationNote.ClasseId, evaluationNote.MatiereId))
                    throw new DomainException(PerimetreEnseignant.MessageHorsCours);
                break;
            case AppreciationMatiere appreciation when !await AppreciationDansSesCoursAsync(request, perimetre, appreciation, ct):
                throw new DomainException(PerimetreEnseignant.MessageHorsCours);
            // Historique et journal (revue du 2026-10-30) : la ligne qu'ils décrivent doit être dans son périmètre. Une ligne encore inconnue
            // du serveur (refusée, ou pas encore poussée) n'a rien à protéger.
            case HistoriquePresence historique
                when await _registre.ObtenirParIdAsync("presence", historique.PresenceId, ct) is Presence decrite && !perimetre.PeutVoirClasse(decrite.ClasseId):
                throw new DomainException(PerimetreEnseignant.MessageHorsPerimetre);
            case JournalAuditNotes journal
                when await _registre.ObtenirParIdAsync("note", journal.NoteId, ct) is Note noteDecrite
                    && await _registre.ObtenirParIdAsync("evaluation", noteDecrite.EvaluationId, ct) is Evaluation evaluationDecrite
                    && !perimetre.PeutNoter(evaluationDecrite.ClasseId, evaluationDecrite.MatiereId):
                throw new DomainException(PerimetreEnseignant.MessageHorsCours);
        }
    }

    /// <summary>Une appréciation porte sur un élève et une matière, pas sur une classe : l'enseignant doit enseigner cette matière dans une
    /// classe où l'élève est inscrit l'année de la période (revue du 2026-10-30). Sans période ni inscriptions lisibles, refus.</summary>
    private async Task<bool> AppreciationDansSesCoursAsync(
        PousserChangementsCommand request, PerimetreEnseignant perimetre, AppreciationMatiere appreciation, CancellationToken ct)
    {
        if (_inscriptions is null
            || await _registre.ObtenirParIdAsync("periodenotation", appreciation.PeriodeId, ct) is not PeriodeNotation periode)
            return false;

        _inscriptionsEtablissement ??= await _inscriptions.ObtenirToutesAsync(request.EtablissementId, ct);
        return _inscriptionsEtablissement.Any(i => i.EleveId == appreciation.EleveId && i.AnneeScolaireId == periode.AnneeScolaireId
            && !i.EstSupprime && perimetre.PeutNoter(i.ClasseId, appreciation.MatiereId));
    }

    private const string DroitValiderEvaluation = "evaluation.valider";

    /// <summary>Ce qu'une évaluation verrouille : tout ce que le poste affiche ou fait compter.</summary>
    private sealed record EtatEvaluation(
        StatutEvaluation Statut, Guid? SoumisPar, Guid? ValidePar, bool Annulee, string? MotifAnnulation, Guid PeriodeId, Guid ClasseId,
        Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId, string Nom, decimal? NoteMaximale, decimal? Coefficient, DateTime DateEvaluation)
    {
        public static EtatEvaluation De(Evaluation e) => new(
            e.Statut, e.SoumisPar, e.ValidePar, e.Annulee, e.MotifAnnulation, e.PeriodeId, e.ClasseId, e.MatiereId, e.EnseignantId,
            e.TypeEvaluationId, e.Nom, e.NoteMaximale, e.Coefficient, e.DateEvaluation);
    }

    /// <summary>Cycle de vie d'une évaluation (revue du 2026-10-30). Sur le poste, seule la direction (evaluation.valider) valide, et touche
    /// une évaluation soumise ou validée (ServiceEvaluationsLocal, ServiceChoixNotesLocal) ; l'enseignant ne travaille que sur son brouillon et
    /// le soumet avec evaluation.soumettre. La fusion générique écrit le statut comme un champ ordinaire : sans ce contrôle, un poste trafiqué
    /// validait lui-même ses notes, ou rouvrait une évaluation déjà validée. Une création suit les règles d'un brouillon.</summary>
    private static void VerifierCycleEvaluation(IReadOnlyList<string>? permissionsAppelant, Evaluation evaluation, EtatEvaluation? avant)
    {
        var permissions = permissionsAppelant ?? [];
        if (permissions.Contains(DroitValiderEvaluation)) return;

        if (avant is { Statut: not StatutEvaluation.Brouillon })
        {
            if (EtatEvaluation.De(evaluation) != avant)
                throw new DomainException(
                    $"L'évaluation « {avant.Nom} » est déjà soumise ou validée : seule la direction peut encore la modifier.");
            return;
        }

        if (evaluation.Statut == StatutEvaluation.Validee || evaluation.ValidePar is not null)
            throw new DomainException("Seule la direction peut valider une évaluation.");
        if (evaluation.Statut == StatutEvaluation.Soumise && !permissions.Contains("evaluation.soumettre"))
            throw new DomainException("Vous n'avez pas la permission nécessaire pour soumettre cette évaluation.");
    }

    /// <summary>Notes d'une évaluation verrouillée ou annulée (revue du 2026-10-30) : sur le poste, seule la direction les touche encore
    /// (ReglesNote.ErreurEvaluationModifiable, ServiceChoixNotesLocal). Vérifié avant la fusion (l'évaluation d'origine) et après (celle où la
    /// note arrive). Une évaluation encore inconnue du serveur n'a pas de verrou à protéger.</summary>
    private async Task VerifierNoteModifiableAsync(IReadOnlyList<string>? permissionsAppelant, Note note, CancellationToken ct)
    {
        if ((permissionsAppelant ?? []).Contains(DroitValiderEvaluation)) return;

        if (await _registre.ObtenirParIdAsync("evaluation", note.EvaluationId, ct) is Evaluation evaluation
            && ReglesNote.ErreurEvaluationModifiable(evaluation.Statut, evaluation.Nom, evaluation.Annulee) is { } refus)
            throw new DomainException(refus);
    }

    /// <summary>Null si le compte n'est pas Enseignant (ou si le contrôle n'est pas câblé) ; vide s'il n'a pas de fiche liée.</summary>
    private async Task<PerimetreEnseignant?> ObtenirPerimetreAsync(PousserChangementsCommand request, CancellationToken ct)
    {
        if (_perimetreCalcule) return _perimetre;
        _perimetreCalcule = true;

        if (_utilisateurRoles is null || _roles is null || _enseignants is null || _affectations is null || request.UtilisateurId is not { } utilisateurId)
            return null;

        var roleIds = (await _utilisateurRoles.ObtenirParUtilisateurAsync(utilisateurId, ct)).Select(r => r.RoleId);
        if (!await PermissionsUtilisateur.EstEnseignantAsync(_roles, roleIds, ct)) return null;

        var fiche = await _enseignants.ObtenirParUtilisateurAsync(utilisateurId, request.EtablissementId, ct);
        _perimetre = fiche is null
            ? PerimetreEnseignant.Vide
            : PerimetreEnseignant.Calculer(fiche.Id, (await _affectations.ObtenirToutesAsync(request.EtablissementId, ct)).Where(a => a.EnseignantId == fiche.Id));
        return _perimetre;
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

    private const string NomTableAcceptationConditions = "acceptationconditions";

    /// <summary>Acceptation des conditions d'utilisation : n'importe quel utilisateur connecté peut la pousser (aucune permission
    /// particulière, c'est l'écran de connexion qui la demande), mais seulement la SIENNE — sinon un compte pourrait faire croire
    /// qu'un collègue a accepté — et seulement en création : une acceptation ne se réécrit jamais. Le document et la version sont
    /// revérifiés ici, la création générique contournant le constructeur du domaine.</summary>
    /// <summary>Travail 16 : un reçu poussé en modification ne peut que passer de « valide » à « annulé », avec un motif ; tout le
    /// reste (numéro, élève, montant, date) est figé. Un reçu annulé ne se rétablit pas.</summary>
    public static void VerifierAnnulationRecu(Recu apres,
        (string NumeroRecu, Guid EleveId, Guid? PaiementId, decimal Montant, DateTime DateEmission, bool Annule) avant)
    {
        if (avant.Annule || !apres.Annule || string.IsNullOrWhiteSpace(apres.MotifAnnulation)
            || apres.NumeroRecu != avant.NumeroRecu || apres.EleveId != avant.EleveId || apres.PaiementId != avant.PaiementId
            || apres.Montant != avant.Montant || apres.DateEmission != avant.DateEmission)
            throw new DomainException("Un reçu enregistré ne se modifie pas : il peut seulement être annulé, avec un motif.");
    }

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
    /// <summary>Une évaluation VERROUILLÉE (validée) rouverte, annulée ou rétablie : le serveur écrit LUI-MÊME la trace (RAPPORT.md §164),
    /// au nom du compte qui pousse. Le journal poussé par le poste reste, mais il est déclaratif : un poste modifié pourrait l'omettre.
    /// Ne refuse rien (VerifierCycleEvaluation a déjà exigé evaluation.valider) ; sans utilisateur connu, aucune trace.</summary>
    private void AjouterAuditEvaluationOfficielle(PousserChangementsCommand request, Evaluation evaluation, EtatEvaluation? avant, DateTime maintenant)
    {
        if (avant is not { Statut: StatutEvaluation.Validee } || request.UtilisateurId is not { } utilisateur || utilisateur == Guid.Empty) return;

        var rouverte = evaluation.Statut != StatutEvaluation.Validee;
        if (!rouverte && evaluation.Annulee == avant.Annulee) return;

        var action = rouverte ? ActionsAudit.Reouverture : evaluation.Annulee ? ActionsAudit.Annulation : ActionsAudit.Restauration;
        _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
            request.EtablissementId, utilisateur, action, maintenant, ModulesAudit.Notes, nameof(Evaluation), evaluation.Id,
            JsonSerializer.Serialize(new { avant.Nom, Statut = avant.Statut.ToString(), avant.Annulee }),
            JsonSerializer.Serialize(new { evaluation.Nom, Statut = evaluation.Statut.ToString(), evaluation.Annulee, evaluation.MotifAnnulation, TraceServeur = true })));
    }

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
