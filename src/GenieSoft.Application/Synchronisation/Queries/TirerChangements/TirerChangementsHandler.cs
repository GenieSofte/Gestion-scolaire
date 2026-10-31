using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Queries.TirerChangements;

public sealed class TirerChangementsHandler : IRequestHandler<TirerChangementsQuery, TirerChangementsReponseDto>
{
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IRegistreEntitesSynchronisables _registre;

    public TirerChangementsHandler(IChangementServeurRepository changementsServeur, IRegistreEntitesSynchronisables registre)
    {
        _changementsServeur = changementsServeur;
        _registre = registre;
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
    };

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

            var horodatages = entite.ObtenirHorodatagesChamps();
            var champs = FusionChampsHelper.ExtraireChamps(entite, horodatages.Keys);

            changementsSortants.Add(new ChangementEntrantDto(
                Guid.NewGuid(), changementServeur.NomTable, entite.Id, changementServeur.TypeOperation, champs, horodatages));
        }

        var nouveauCurseur = changementsServeur.Count > 0 ? changementsServeur[^1].NumeroSequence : request.Curseur;
        return new TirerChangementsReponseDto(changementsSortants, nouveauCurseur, plusDeChangements);
    }
}
