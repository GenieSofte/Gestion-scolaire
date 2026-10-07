using MediatR;

namespace GenieSoft.Application.ModesPaiement.Commands.ArchiverModePaiement;

public sealed record ArchiverModePaiementCommand(Guid EtablissementId, Guid ModePaiementId, Guid? UtilisateurId) : IRequest<Unit>;
