using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.AjouterClasseSessionExamen;

/// <summary>Point 12.2 de l'audit (ajout de classe après création) — la liste de classes
/// d'une session d'examen n'était jusqu'ici fixée qu'à la création
/// (<see cref="GenieSoft.Application.SessionsExamen.Commands.CreerSessionExamen.CreerSessionExamenHandler"/>),
/// sans aucun moyen d'en ajouter une a posteriori. Utilisable seulement tant que la session
/// est encore à l'étape ListeConstituee (avant transmission) — même permission que la
/// création ("session_examen.creer"), puisque c'est la même opération (constituer la liste
/// de candidats), seulement différée dans le temps. Réplique exactement le même filtre
/// "élève actif inscrit dans une classe choisie" que CreerSessionExamenHandler.</summary>
public sealed class AjouterClasseSessionExamenHandler : IRequestHandler<AjouterClasseSessionExamenCommand, int>
{
    private readonly ISessionExamenRepository _sessions;
    private readonly IClasseRepository _classes;
    private readonly INiveauClasseRepository _niveauxClasses;
    private readonly IInscriptionRepository _inscriptions;
    private readonly IEleveRepository _eleves;
    private readonly ICandidatExamenRepository _candidats;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public AjouterClasseSessionExamenHandler(
        ISessionExamenRepository sessions, IClasseRepository classes, INiveauClasseRepository niveauxClasses,
        IInscriptionRepository inscriptions, IEleveRepository eleves, ICandidatExamenRepository candidats,
        IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _sessions = sessions;
        _classes = classes;
        _niveauxClasses = niveauxClasses;
        _inscriptions = inscriptions;
        _eleves = eleves;
        _candidats = candidats;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<int> Handle(AjouterClasseSessionExamenCommand request, CancellationToken ct)
    {
        var session = await _sessions.ObtenirParIdAsync(request.SessionExamenId, request.EtablissementId, ct);
        if (session is null)
            throw new RessourceReferenceeIntrouvableException("session d'examen");

        if (session.Etape != EtapeSessionExamen.ListeConstituee)
            throw new ErreurValidationException(["Une classe ne peut être ajoutée qu'avant la transmission de la liste des candidats."]);

        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        var niveau = await _niveauxClasses.ObtenirParIdAsync(classe.NiveauClasseId, request.EtablissementId, ct);
        if (niveau is null || niveau.TypeExamenAssocie != session.Type)
            throw new ErreurValidationException(
                [$"La classe « {classe.Nom} » n'est pas associée à l'examen {session.Type} — configurez l'association dans Paramètres → Académique."]);

        var inscriptions = await _inscriptions.ObtenirToutesAsync(request.EtablissementId, ct);
        var eleves = await _eleves.ObtenirTousAsync(request.EtablissementId, ct);
        var elevesParId = eleves.ToDictionary(e => e.Id);

        var candidatsExistants = await _candidats.ObtenirParSessionAsync(session.Id, request.EtablissementId, ct);
        var eleveIdsExistants = candidatsExistants.Select(c => c.EleveId).ToHashSet();

        var nouveauxCandidats = new Dictionary<Guid, Guid>();
        foreach (var inscription in inscriptions)
        {
            if (inscription.ClasseId != request.ClasseId) continue;
            if (eleveIdsExistants.Contains(inscription.EleveId)) continue;
            if (!elevesParId.TryGetValue(inscription.EleveId, out var eleve) || !eleve.Actif) continue;

            nouveauxCandidats.TryAdd(inscription.EleveId, inscription.ClasseId);
        }

        if (nouveauxCandidats.Count == 0)
            throw new ErreurValidationException(["Aucun nouvel élève actif trouvé dans cette classe."]);

        foreach (var (eleveId, classeId) in nouveauxCandidats)
        {
            _candidats.Ajouter(new CandidatExamen(request.EtablissementId, session.Id, eleveId, classeId));
        }

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new
            {
                Source = "AjoutClasse",
                request.ClasseId,
                NombreCandidatsAjoutes = nouveauxCandidats.Count,
            });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.AjoutCandidats, _horloge.Maintenant,
                ModulesAudit.Examen, nameof(SessionExamen), session.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return nouveauxCandidats.Count;
    }
}
