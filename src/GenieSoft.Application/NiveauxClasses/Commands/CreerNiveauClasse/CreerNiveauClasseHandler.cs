using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.NiveauxClasses.Commands.CreerNiveauClasse;

public sealed class CreerNiveauClasseHandler : IRequestHandler<CreerNiveauClasseCommand, Guid>
{
    private readonly INiveauClasseRepository _niveauxClasses;
    private readonly IUnitOfWork _uow;

    public CreerNiveauClasseHandler(INiveauClasseRepository niveauxClasses, IUnitOfWork uow)
    {
        _niveauxClasses = niveauxClasses;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerNiveauClasseCommand request, CancellationToken ct)
    {
        var niveauClasse = new NiveauClasse(request.EtablissementId, request.Nom, request.Cycle, request.TypeExamenAssocie);

        _niveauxClasses.Ajouter(niveauClasse);
        await _uow.EnregistrerAsync(ct);

        return niveauClasse.Id;
    }
}
