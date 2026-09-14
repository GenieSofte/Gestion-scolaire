using MediatR;

namespace GenieSoft.Application.ModesPaiement.Queries.ObtenirModesPaiement;

public sealed record ObtenirModesPaiementQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<ModePaiementDto>>;
