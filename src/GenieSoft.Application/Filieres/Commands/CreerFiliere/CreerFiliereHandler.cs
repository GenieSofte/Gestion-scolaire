using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Filieres.Commands.CreerFiliere;

public sealed class CreerFiliereHandler : IRequestHandler<CreerFiliereCommand, Guid>
{
    private readonly IFiliereRepository _filieres;
    private readonly ITypeFiliereRepository _typesFilieres;
    private readonly IUnitOfWork _uow;

    public CreerFiliereHandler(IFiliereRepository filieres, ITypeFiliereRepository typesFilieres, IUnitOfWork uow)
    {
        _filieres = filieres;
        _typesFilieres = typesFilieres;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerFiliereCommand request, CancellationToken ct)
    {
        var typeFiliere = await _typesFilieres.ObtenirParIdAsync(request.TypeFiliereId, ct);
        if (typeFiliere is null || (!typeFiliere.Systeme && typeFiliere.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("type de filière");

        var filiere = new Filiere(request.EtablissementId, request.Nom, request.TypeFiliereId);

        _filieres.Ajouter(filiere);
        await _uow.EnregistrerAsync(ct);

        return filiere.Id;
    }
}
