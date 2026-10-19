using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Classes.Commands.ReactiverClasse;

/// <summary>Annule un archivage de classe (Point 7.5 de l'audit, mécanisme transverse
/// Archiver/Réactiver) — symétrique d'<see cref="GenieSoft.Application.Classes.Commands.ArchiverClasse.ArchiverClasseHandler"/>,
/// réutilise la même permission "classe.archiver" (aucun rôle ne détient une permission
/// "classe.reactiver" séparée — même convention que ReactiverEtablissement, qui réutilise
/// "etablissement.modifier").</summary>
public sealed class ReactiverClasseHandler : IRequestHandler<ReactiverClasseCommand, Unit>
{
    private readonly IClasseRepository _classes;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ReactiverClasseHandler(IClasseRepository classes, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _classes = classes;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ReactiverClasseCommand request, CancellationToken ct)
    {
        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        classe.Restaurer(_horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
