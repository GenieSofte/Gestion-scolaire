using MediatR;

namespace GenieSoft.Application.Appareils.Commands.CreerAppareil;

public sealed record CreerAppareilCommand(
    Guid AppareilId, Guid EtablissementId, string NomAppareil, string TypeAppareil, string? EmpreinteMaterielle = null) : IRequest<Guid>;
