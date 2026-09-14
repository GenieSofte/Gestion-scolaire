using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Tuteurs.Commands.CreerTuteur;

public sealed class CreerTuteurHandler : IRequestHandler<CreerTuteurCommand, Guid>
{
    private readonly ITuteurRepository _tuteurs;
    private readonly IUnitOfWork _uow;

    public CreerTuteurHandler(ITuteurRepository tuteurs, IUnitOfWork uow)
    {
        _tuteurs = tuteurs;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerTuteurCommand request, CancellationToken ct)
    {
        var tuteur = new Tuteur(
            request.EtablissementId, request.Prenom, request.Nom, request.TelephonePrincipal,
            request.LienParente, request.TelephoneSecondaire, request.EstPayeur);

        _tuteurs.Ajouter(tuteur);
        await _uow.EnregistrerAsync(ct);

        return tuteur.Id;
    }
}
