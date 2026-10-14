using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.SuspendreEtablissement;

public sealed record SuspendreEtablissementCommand(Guid EtablissementId, string Motif) : IRequest<Unit>;
