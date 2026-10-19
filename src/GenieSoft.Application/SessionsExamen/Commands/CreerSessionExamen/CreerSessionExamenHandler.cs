using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.CreerSessionExamen;

/// <summary>Constitue la liste de candidats à la création : tout élève actif
/// inscrit dans l'une des classes choisies devient candidat, sa classe
/// capturée telle quelle (voir CandidatExamen). Le choix des classes reste un
/// geste humain (recommandation UX/UI validée du 2026-09-20), mais depuis
/// l'audit du 2026-10-06 il est borné par le niveau : chaque classe choisie
/// doit appartenir à un niveau dont <see cref="NiveauClasse.TypeExamenAssocie"/>
/// correspond exactement au type d'examen de la session — paramétré une fois
/// par établissement (Paramètres → Académique), jamais déduit d'un nom de
/// niveau codé en dur ("3ème", "Terminale"), puisque ces noms sont libres par
/// établissement (voir le commentaire de tête de NiveauClasse). Revérifié ici
/// côté serveur même si le Client ne propose déjà que les classes éligibles :
/// jamais faire confiance au client seul pour une règle métier.</summary>
public sealed class CreerSessionExamenHandler : IRequestHandler<CreerSessionExamenCommand, Guid>
{
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IClasseRepository _classes;
    private readonly INiveauClasseRepository _niveauxClasses;
    private readonly IInscriptionRepository _inscriptions;
    private readonly IEleveRepository _eleves;
    private readonly ISessionExamenRepository _sessions;
    private readonly ICandidatExamenRepository _candidats;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public CreerSessionExamenHandler(
        IAnneeScolaireRepository anneesScolaires, IClasseRepository classes, INiveauClasseRepository niveauxClasses,
        IInscriptionRepository inscriptions, IEleveRepository eleves, ISessionExamenRepository sessions,
        ICandidatExamenRepository candidats, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _anneesScolaires = anneesScolaires;
        _classes = classes;
        _niveauxClasses = niveauxClasses;
        _inscriptions = inscriptions;
        _eleves = eleves;
        _sessions = sessions;
        _candidats = candidats;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerSessionExamenCommand request, CancellationToken ct)
    {
        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire");

        var classesChoisies = new HashSet<Guid>(request.ClasseIds);
        foreach (var classeId in classesChoisies)
        {
            var classe = await _classes.ObtenirParIdAsync(classeId, request.EtablissementId, ct);
            if (classe is null)
                throw new RessourceReferenceeIntrouvableException("classe");

            var niveau = await _niveauxClasses.ObtenirParIdAsync(classe.NiveauClasseId, request.EtablissementId, ct);
            if (niveau is null || niveau.TypeExamenAssocie != request.Type)
                throw new ErreurValidationException(
                    [$"La classe « {classe.Nom} » n'est pas associée à l'examen {request.Type} — configurez l'association dans Paramètres → Académique."]);
        }

        var inscriptions = await _inscriptions.ObtenirToutesAsync(request.EtablissementId, ct);
        var eleves = await _eleves.ObtenirTousAsync(request.EtablissementId, ct);
        var elevesParId = eleves.ToDictionary(e => e.Id);

        var candidatsParEleve = new Dictionary<Guid, Guid>();
        foreach (var inscription in inscriptions)
        {
            if (!classesChoisies.Contains(inscription.ClasseId)) continue;
            if (!elevesParId.TryGetValue(inscription.EleveId, out var eleve) || !eleve.Actif) continue;

            candidatsParEleve.TryAdd(inscription.EleveId, inscription.ClasseId);
        }

        if (candidatsParEleve.Count == 0)
            throw new ErreurValidationException(["Aucun élève actif trouvé dans les classes sélectionnées."]);

        var session = new SessionExamen(request.EtablissementId, request.Type, request.AnneeScolaireId);
        _sessions.Ajouter(session);

        foreach (var (eleveId, classeId) in candidatsParEleve)
        {
            _candidats.Ajouter(new CandidatExamen(request.EtablissementId, session.Id, eleveId, classeId));
        }

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new
            {
                Type = session.Type.ToString(),
                session.AnneeScolaireId,
                NombreCandidats = candidatsParEleve.Count,
            });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.Creation, DateTime.UtcNow,
                ModulesAudit.Examen, nameof(SessionExamen), session.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return session.Id;
    }
}
