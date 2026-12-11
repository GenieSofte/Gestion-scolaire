using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.ModifierIdentiteEtablissement;

public sealed class ModifierIdentiteEtablissementHandler : IRequestHandler<ModifierIdentiteEtablissementCommand, Unit>
{
    private readonly IEtablissementRepository _etablissements;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierIdentiteEtablissementHandler(IEtablissementRepository etablissements, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _etablissements = etablissements;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierIdentiteEtablissementCommand request, CancellationToken ct)
    {
        var etablissement = await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct);
        if (etablissement is null)
            throw new RessourceReferenceeIntrouvableException("établissement");

        etablissement.ModifierIdentite(
            request.Nom, request.Ville, request.Region, request.Telephone, request.Email,
            request.LogoUrl, request.NomSignataire, request.FonctionSignataire, request.NumeroAgrement, _horloge.Maintenant);

        if (request.Mentions is { } mentions)
            etablissement.ModifierMentionsOfficielles(
                mentions.IntituleEtat, mentions.DeviseNationale, mentions.MinistereGeneral, mentions.MinistereProfessionnel,
                mentions.DirectionRegionale, _horloge.Maintenant);

        if (request.CouleurCarte is { } couleur)
            etablissement.ModifierCouleurCarte(couleur, _horloge.Maintenant);

        if (request.LogoCarteEnTete is { } enTete)
            etablissement.ModifierLogoCarteEnTete(enTete, _horloge.Maintenant);

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
