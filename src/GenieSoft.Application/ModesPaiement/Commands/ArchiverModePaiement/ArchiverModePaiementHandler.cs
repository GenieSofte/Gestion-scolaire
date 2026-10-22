using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.ModesPaiement.Commands.ArchiverModePaiement;

/// <summary>Archive (supprime logiquement, <see cref="GenieSoft.Domain.Common.EntiteBase.MarquerSupprime"/>)
/// un mode de paiement personnalisé — audit équipe pluridisciplinaire dédié à la modale "Enregistrer
/// un paiement" (RAPPORT.md) : jusqu'ici, une création par erreur restait définitivement dans la
/// liste, sans aucun recours. Un mode système ne peut pas être archivé par un établissement —
/// message dédié plutôt qu'un "introuvable" trompeur.</summary>
public sealed class ArchiverModePaiementHandler : IRequestHandler<ArchiverModePaiementCommand, Unit>
{
    private readonly IModePaiementRepository _modesPaiement;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverModePaiementHandler(IModePaiementRepository modesPaiement, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _modesPaiement = modesPaiement;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverModePaiementCommand request, CancellationToken ct)
    {
        var modePaiement = await _modesPaiement.ObtenirParIdAsync(request.ModePaiementId, ct);
        if (modePaiement is null || (!modePaiement.Systeme && modePaiement.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("mode de paiement");

        if (modePaiement.Systeme)
            throw new ErreurValidationException([$"« {modePaiement.Libelle} » est un mode de paiement fourni par GénieSchool et ne peut pas être archivé."]);

        modePaiement.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
