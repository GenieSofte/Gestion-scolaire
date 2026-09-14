using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Commands.CreerJournalConflit;

public sealed class CreerJournalConflitHandler : IRequestHandler<CreerJournalConflitCommand, Guid>
{
    private readonly IJournalConflitRepository _conflits;
    private readonly IAppareilRepository _appareils;
    private readonly IUnitOfWork _uow;

    public CreerJournalConflitHandler(IJournalConflitRepository conflits, IAppareilRepository appareils, IUnitOfWork uow)
    {
        _conflits = conflits;
        _appareils = appareils;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerJournalConflitCommand request, CancellationToken ct)
    {
        if (request.AppareilSource1Id.HasValue
            && await _appareils.ObtenirParIdAsync(request.AppareilSource1Id.Value, request.EtablissementId, ct) is null)
            throw new RessourceReferenceeIntrouvableException("appareil source 1");

        if (request.AppareilSource2Id.HasValue
            && await _appareils.ObtenirParIdAsync(request.AppareilSource2Id.Value, request.EtablissementId, ct) is null)
            throw new RessourceReferenceeIntrouvableException("appareil source 2");

        var conflit = new JournalConflit(
            request.EtablissementId, request.NomTable, request.EnregistrementId,
            request.AppareilSource1Id, request.AppareilSource2Id, request.DonneesConflit, DateTime.UtcNow);

        _conflits.Ajouter(conflit);
        await _uow.EnregistrerAsync(ct);

        return conflit.Id;
    }
}
