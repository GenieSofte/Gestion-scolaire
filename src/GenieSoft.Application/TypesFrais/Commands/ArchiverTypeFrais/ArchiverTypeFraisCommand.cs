using MediatR;

namespace GenieSoft.Application.TypesFrais.Commands.ArchiverTypeFrais;

public sealed record ArchiverTypeFraisCommand(Guid EtablissementId, Guid TypeFraisId, Guid? UtilisateurId) : IRequest<Unit>;
