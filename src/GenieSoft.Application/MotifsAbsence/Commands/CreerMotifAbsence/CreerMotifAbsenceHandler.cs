using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.MotifsAbsence.Commands.CreerMotifAbsence;

public sealed class CreerMotifAbsenceHandler : IRequestHandler<CreerMotifAbsenceCommand, Guid>
{
    private readonly IMotifAbsenceRepository _motifs;
    private readonly IUnitOfWork _uow;

    public CreerMotifAbsenceHandler(IMotifAbsenceRepository motifs, IUnitOfWork uow)
    {
        _motifs = motifs;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerMotifAbsenceCommand request, CancellationToken ct)
    {
        var motif = new MotifAbsence(request.Code, request.Libelle, request.Systeme, request.EtablissementId);

        _motifs.Ajouter(motif);
        await _uow.EnregistrerAsync(ct);

        return motif.Id;
    }
}
