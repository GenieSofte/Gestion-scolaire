using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesFrais.Commands.ArchiverTypeFrais;

/// <summary>Archive (supprime logiquement, <see cref="GenieSoft.Domain.Common.EntiteBase.MarquerSupprime"/>)
/// un type de frais personnalisé — audit équipe pluridisciplinaire dédié à la modale "Assigner des
/// frais" (RAPPORT.md) : jusqu'ici, une création par erreur (ex. faute de frappe) restait
/// définitivement dans la liste, sans aucun recours. Un type système (partagé par tous les
/// établissements) ne peut pas être archivé par un établissement — message dédié plutôt qu'un
/// "introuvable" trompeur.</summary>
public sealed class ArchiverTypeFraisHandler : IRequestHandler<ArchiverTypeFraisCommand, Unit>
{
    private readonly ITypeFraisRepository _typesFrais;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverTypeFraisHandler(ITypeFraisRepository typesFrais, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _typesFrais = typesFrais;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverTypeFraisCommand request, CancellationToken ct)
    {
        var typeFrais = await _typesFrais.ObtenirParIdAsync(request.TypeFraisId, ct);
        if (typeFrais is null || (!typeFrais.Systeme && typeFrais.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("type de frais");

        if (typeFrais.Systeme)
            throw new ErreurValidationException([$"« {typeFrais.Nom} » est un type de frais fourni par GénieSchool et ne peut pas être archivé."]);

        typeFrais.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
