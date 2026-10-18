using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Eleves.Commands.ModifierEleve;

public sealed class ModifierEleveHandler : IRequestHandler<ModifierEleveCommand, Unit>
{
    private readonly IEleveRepository _eleves;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierEleveHandler(IEleveRepository eleves, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _eleves = eleves;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierEleveCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        eleve.Modifier(
            request.Prenom, request.Nom, request.DateNaissance, request.Sexe,
            request.LieuNaissance, request.EtablissementPrecedent, request.PhotoNomFichier, request.Adresse, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
