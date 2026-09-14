using MediatR;

namespace GenieSoft.Application.MotifsAbsence.Commands.CreerMotifAbsence;

public sealed record CreerMotifAbsenceCommand(string Code, string Libelle, bool Systeme, Guid? EtablissementId) : IRequest<Guid>;
