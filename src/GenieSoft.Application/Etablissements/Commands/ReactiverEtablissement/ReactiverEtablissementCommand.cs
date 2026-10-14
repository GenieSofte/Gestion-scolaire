using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.ReactiverEtablissement;

public sealed record ReactiverEtablissementCommand(Guid EtablissementId) : IRequest<Unit>;
