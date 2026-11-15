using GenieSoft.Application.Enseignants;
using GenieSoft.Application.Utilisateurs;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Queries.TirerChangements;

public sealed class TirerChangementsHandler : IRequestHandler<TirerChangementsQuery, TirerChangementsReponseDto>
{
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IRegistreEntitesSynchronisables _registre;
    private readonly IUtilisateurRoleRepository? _utilisateurRoles;
    private readonly IRoleRepository? _roles;
    private readonly IEnseignantRepository? _enseignants;
    private readonly IAffectationEnseignantRepository? _affectations;
    private readonly IInscriptionRepository? _inscriptions;
    private bool _perimetreCalcule;
    private PerimetreEnseignant? _perimetre;
    private HashSet<Guid>? _elevesDuPerimetre;

    public TirerChangementsHandler(
        IChangementServeurRepository changementsServeur,
        IRegistreEntitesSynchronisables registre,
        IUtilisateurRoleRepository? utilisateurRoles = null,
        IRoleRepository? roles = null,
        IEnseignantRepository? enseignants = null,
        IAffectationEnseignantRepository? affectations = null,
        IInscriptionRepository? inscriptions = null)
    {
        _changementsServeur = changementsServeur;
        _registre = registre;
        _utilisateurRoles = utilisateurRoles;
        _roles = roles;
        _enseignants = enseignants;
        _affectations = affectations;
        _inscriptions = inscriptions;
    }

    /// <summary>
    /// Tables sensibles et permission(s) de lecture exigée(s), l'une suffit (RAPPORT.md §144). Avant, tout poste recevait toute l'école,
    /// quel que soit le rôle : comptes, paiements, dépenses, parents… Masquer un écran ne protégeait rien, les données étaient déjà dans la base
    /// du poste. Les tables de référence (classes, matières, élèves, périodes…) restent envoyées à tous : chaque rôle en a besoin hors ligne.
    /// Limite : une permission accordée plus tard ne fait pas redescendre les lignes déjà passées ; il faut réinitialiser le poste.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string[]> PermissionsLectureParTable = new Dictionary<string, string[]>
    {
        ["paiement"] = ["paiement.consulter"],
        ["recu"] = ["recu.consulter", "paiement.consulter"],
        ["echeancier"] = ["echeancier.consulter"],
        ["synthesefinanciereeleve"] = ["synthese_financiere.consulter", "paiement.consulter"],
        ["depense"] = ["depense.consulter"],
        ["categoriedepense"] = ["categorie_depense.consulter", "depense.consulter"],
        // Salaire prévu des enseignants (spec 2026-11-03) : réservé à qui voit les dépenses, comme les paiements de salaire.
        ["remunerationenseignant"] = ["depense.consulter"],
        ["tuteur"] = ["tuteur.consulter"],
        ["elevetuteur"] = ["eleve_tuteur.consulter", "tuteur.consulter"],
        ["documenteleve"] = ["document_eleve.consulter"],
        ["documentgenere"] = ["document_genere.consulter"],
        ["journalaudit"] = ["journal_audit.consulter"],
        ["journalconflit"] = ["journal_conflit.consulter"],
        ["sanction"] = ["sanction.consulter"],
        ["stage"] = ["stage.consulter"],
        ["sessionexamen"] = ["session_examen.consulter"],
        ["candidatexamen"] = ["session_examen.consulter"],
        // Données scolaires (RAPPORT.md §148) : jamais sur le poste d'un compte qui n'a pas à les voir (Comptable, par exemple).
        ["evaluation"] = ["evaluation.consulter", "note.consulter"],
        ["note"] = ["note.consulter"],
        ["journalauditnotes"] = ["note.consulter"],
        ["syntheseperiodeeleve"] = ["synthese_periode.consulter", "note.consulter", "bulletin.consulter"],
        ["bulletin"] = ["bulletin.consulter"],
        ["lignebulletin"] = ["bulletin.consulter"],
        ["synthesebulletin"] = ["bulletin.consulter"],
        ["appreciationmatiere"] = ["bulletin.consulter", "note.consulter"],
        ["decisionconseilclasse"] = ["bulletin.consulter"],
        ["presence"] = ["presence.consulter"],
        ["historiquepresence"] = ["presence.consulter"],
        ["autorisationsortie"] = ["autorisation_sortie.consulter"],
        ["alerteabsence"] = ["alerte_absence.consulter"],
        ["incidentdisciplinaire"] = ["incident_disciplinaire.consulter"],
        ["creneauedt"] = ["creneau_edt.consulter"],
        ["periodeedt"] = ["creneau_edt.consulter"],
        // AUDIT Y4 : signature et cachet servent à imprimer bulletins, certificats et cartes ; photos réservées à qui consulte les élèves.
        ["visuelofficiel"] = ["etablissement.signature_gerer", "bulletin.consulter", "document_genere.creer", "carte_scolaire.emettre", "carte_scolaire.remplacer"],
        ["photoeleve"] = ["eleve.consulter"],
    };

    /// <summary>
    /// AUDIT Y4 et Y6 : champs retirés d'une ligne qui descend par ailleurs. Liste vide : le champ ne descend jamais.
    /// La clé de contrôle des cartes permet d'en fabriquer de fausses ; le tampon de sécurité et les compteurs de verrouillage
    /// sont l'affaire du serveur (le poste tient ses propres compteurs hors ligne).
    /// </summary>
    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string[]>> ChampsReserves =
        new Dictionary<string, IReadOnlyDictionary<string, string[]>>
        {
            ["etablissement"] = new Dictionary<string, string[]>
            {
                [nameof(Etablissement.CleVerificationCarte)] = ["carte_scolaire.emettre", "carte_scolaire.remplacer"],
            },
            ["enseignant"] = new Dictionary<string, string[]>
            {
                [nameof(Enseignant.NumeroCarteIdentite)] = AccesNumeroCarteIdentite.Permissions,
            },
            ["utilisateur"] = new Dictionary<string, string[]>
            {
                [nameof(Utilisateur.TamponSecurite)] = [],
                [nameof(Utilisateur.TentativesEchec)] = [],
                [nameof(Utilisateur.VerrouilleJusquA)] = [],
            },
        };

    private static bool PeutLireChamp(TirerChangementsQuery request, string table, string champ)
    {
        if (!ChampsReserves.TryGetValue(table, out var champs) || !champs.TryGetValue(champ, out var exigees)) return true;
        return request.Permissions is { } permissions && exigees.Any(permissions.Contains);
    }

    /// <summary>Tables dont un enseignant ne reçoit que les lignes de ses classes (AUDIT Y5) : même périmètre qu'au push.</summary>
    private static readonly HashSet<string> TablesDuPerimetre =
    [
        "evaluation", "note", "journalauditnotes", "presence", "historiquepresence", "syntheseperiodeeleve",
        "bulletin", "lignebulletin", "synthesebulletin", "appreciationmatiere", "decisionconseilclasse", "periodeedt",
    ];

    /// <summary>Un compte reçoit sa propre ligne « utilisateur » (connexion hors ligne) ; celles des autres seulement avec utilisateur.consulter.</summary>
    private static bool PeutLire(TirerChangementsQuery request, string table, Guid enregistrementId)
    {
        if (request.Permissions is not { } permissions) return true;

        if (table == "utilisateur")
            return enregistrementId == request.UtilisateurId || permissions.Contains("utilisateur.consulter");

        return !PermissionsLectureParTable.TryGetValue(table, out var exigees) || exigees.Any(permissions.Contains);
    }

    public async Task<TirerChangementsReponseDto> Handle(TirerChangementsQuery request, CancellationToken ct)
    {
        const int tailleMax = 500;

        var changementsServeur = await _changementsServeur.ObtenirDepuisAsync(request.EtablissementId, request.Curseur, tailleMax + 1, ct);
        var plusDeChangements = changementsServeur.Count > tailleMax;
        if (plusDeChangements)
        {
            changementsServeur = changementsServeur.Take(tailleMax).ToList();
        }

        var changementsSortants = new List<ChangementEntrantDto>();

        foreach (var changementServeur in changementsServeur)
        {
            if (EntitesSynchronisables.ObtenirType(changementServeur.NomTable) is null)
            {
                continue;
            }

            if (!PeutLire(request, changementServeur.NomTable, changementServeur.EnregistrementId))
            {
                continue; // le curseur avance quand même : la ligne n'est simplement pas envoyée à ce poste
            }

            var entite = await _registre.ObtenirParIdAsync(changementServeur.NomTable, changementServeur.EnregistrementId, ct);
            if (entite is null)
            {
                continue;
            }

            // AUDIT Y1 : le registre cherche par clé seule ; une ligne d'une autre école n'est jamais envoyée, même si le journal la cite.
            if (EntiteEtablissementHelper.ObtenirEtablissementId(entite) is { } etablissementEntite && etablissementEntite != request.EtablissementId)
            {
                continue;
            }

            if (TablesDuPerimetre.Contains(changementServeur.NomTable)
                && await ObtenirPerimetreAsync(request, ct) is { } perimetre
                && !await DansLePerimetreAsync(request, perimetre, entite, ct))
            {
                continue;
            }

            var horodatages = entite.ObtenirHorodatagesChamps()
                .Where(h => PeutLireChamp(request, changementServeur.NomTable, h.Key))
                .ToDictionary(h => h.Key, h => h.Value);
            var champs = FusionChampsHelper.ExtraireChamps(entite, horodatages.Keys);

            changementsSortants.Add(new ChangementEntrantDto(
                Guid.NewGuid(), changementServeur.NomTable, entite.Id, changementServeur.TypeOperation, champs, horodatages));
        }

        var nouveauCurseur = changementsServeur.Count > 0 ? changementsServeur[^1].NumeroSequence : request.Curseur;
        return new TirerChangementsReponseDto(changementsSortants, nouveauCurseur, plusDeChangements);
    }

    private async Task<PerimetreEnseignant?> ObtenirPerimetreAsync(TirerChangementsQuery request, CancellationToken ct)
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

    /// <summary>Une ligne scolaire est visible si sa classe est dans le périmètre ; à défaut de classe, on remonte à la ligne qu'elle décrit.</summary>
    private async Task<bool> DansLePerimetreAsync(TirerChangementsQuery request, PerimetreEnseignant perimetre, object entite, CancellationToken ct)
    {
        switch (entite)
        {
            case Evaluation e: return perimetre.PeutVoirClasse(e.ClasseId);
            case Presence p: return perimetre.PeutVoirClasse(p.ClasseId);
            case SynthesePeriodeEleve s: return perimetre.PeutVoirClasse(s.ClasseId);
            case Bulletin b: return perimetre.PeutVoirClasse(b.ClasseId);
            case DecisionConseilClasse d: return perimetre.PeutVoirClasse(d.ClasseId);
            case PeriodeEdt pe: return perimetre.PeutVoirClasse(pe.ClasseId);
            case Note n:
                return await _registre.ObtenirParIdAsync("evaluation", n.EvaluationId, ct) is Evaluation ev && perimetre.PeutVoirClasse(ev.ClasseId);
            case HistoriquePresence h:
                return await _registre.ObtenirParIdAsync("presence", h.PresenceId, ct) is Presence pr && perimetre.PeutVoirClasse(pr.ClasseId);
            case JournalAuditNotes j:
                return await _registre.ObtenirParIdAsync("note", j.NoteId, ct) is Note note && await DansLePerimetreAsync(request, perimetre, note, ct);
            case LigneBulletin l:
                return await _registre.ObtenirParIdAsync("bulletin", l.BulletinId, ct) is Bulletin bl && perimetre.PeutVoirClasse(bl.ClasseId);
            case SyntheseBulletin sb:
                return await _registre.ObtenirParIdAsync("bulletin", sb.BulletinId, ct) is Bulletin bs && perimetre.PeutVoirClasse(bs.ClasseId);
            case AppreciationMatiere a:
                if (_inscriptions is null) return false;
                _elevesDuPerimetre ??= (await _inscriptions.ObtenirToutesAsync(request.EtablissementId, ct))
                    .Where(i => !i.EstSupprime && perimetre.PeutVoirClasse(i.ClasseId)).Select(i => i.EleveId).ToHashSet();
                return _elevesDuPerimetre.Contains(a.EleveId);
            default:
                return true;
        }
    }
}
