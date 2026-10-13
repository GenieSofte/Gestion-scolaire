using MediatR;

namespace GenieSoft.Application.Appareils.Commands.EnregistrerContactLicenceAppareil;

public sealed record EnregistrerContactLicenceAppareilCommand(
    Guid AppareilId, Guid EtablissementId, string NomAppareil, string TypeAppareil, string? EmpreinteMaterielle)
    : IRequest<GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil.StatutLicenceAppareilDto>;
