using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.BaremesNotation.Commands.CreerBaremeNotation;

public sealed class CreerBaremeNotationHandler : IRequestHandler<CreerBaremeNotationCommand, Guid>
{
    private readonly IBaremeNotationRepository _baremes;
    private readonly IUnitOfWork _uow;

    public CreerBaremeNotationHandler(IBaremeNotationRepository baremes, IUnitOfWork uow)
    {
        _baremes = baremes;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerBaremeNotationCommand request, CancellationToken ct)
    {
        var bareme = new BaremeNotation(request.NoteMaximale, request.Systeme, request.EtablissementId, request.RegleArrondi);

        _baremes.Ajouter(bareme);
        await _uow.EnregistrerAsync(ct);

        return bareme.Id;
    }
}
