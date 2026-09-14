using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Commands.CreerAppareil;

public sealed class CreerAppareilHandler : IRequestHandler<CreerAppareilCommand, Guid>
{
    private readonly IAppareilRepository _appareils;
    private readonly IUnitOfWork _uow;

    public CreerAppareilHandler(IAppareilRepository appareils, IUnitOfWork uow)
    {
        _appareils = appareils;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerAppareilCommand request, CancellationToken ct)
    {
        var appareil = new Appareil(request.EtablissementId, request.NomAppareil, request.TypeAppareil);

        _appareils.Ajouter(appareil);
        await _uow.EnregistrerAsync(ct);

        return appareil.Id;
    }
}
