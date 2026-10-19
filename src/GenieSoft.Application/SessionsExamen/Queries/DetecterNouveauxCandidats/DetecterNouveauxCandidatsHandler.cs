using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Queries.DetecterNouveauxCandidats;

/// <summary>Point 12.3 de l'audit (détection automatique des inscriptions) — tant que la
/// session est encore à l'étape ListeConstituee, détecte les élèves inscrits dans une classe
/// déjà représentée dans la session mais pas encore candidats (ex. inscrits après la création
/// de la session). Une fois la session Transmise, revient au comportement figé actuel (liste
/// volontairement stable, pas recalculée) : renvoie toujours une liste vide, sans qu'aucun
/// appelant (l'UI) n'ait besoin de connaître cette règle lui-même.</summary>
public sealed class DetecterNouveauxCandidatsHandler : IRequestHandler<DetecterNouveauxCandidatsQuery, IReadOnlyList<NouveauCandidatDetecteDto>>
{
    private readonly ISessionExamenRepository _sessions;
    private readonly ICandidatExamenRepository _candidats;
    private readonly IInscriptionRepository _inscriptions;
    private readonly IEleveRepository _eleves;

    public DetecterNouveauxCandidatsHandler(
        ISessionExamenRepository sessions, ICandidatExamenRepository candidats, IInscriptionRepository inscriptions, IEleveRepository eleves)
    {
        _sessions = sessions;
        _candidats = candidats;
        _inscriptions = inscriptions;
        _eleves = eleves;
    }

    public async Task<IReadOnlyList<NouveauCandidatDetecteDto>> Handle(DetecterNouveauxCandidatsQuery request, CancellationToken ct)
    {
        var session = await _sessions.ObtenirParIdAsync(request.SessionExamenId, request.EtablissementId, ct);
        if (session is null || session.Etape != EtapeSessionExamen.ListeConstituee)
            return [];

        var candidatsExistants = await _candidats.ObtenirParSessionAsync(session.Id, request.EtablissementId, ct);
        var inscriptions = await _inscriptions.ObtenirToutesAsync(request.EtablissementId, ct);
        var eleves = await _eleves.ObtenirTousAsync(request.EtablissementId, ct);

        var detectes = DetectionNouveauxCandidats.Detecter(candidatsExistants, inscriptions, eleves);

        return detectes.Select(kv => new NouveauCandidatDetecteDto(kv.Key, kv.Value)).ToList();
    }
}
