using MediatR;

namespace GenieSoft.Application.PeriodesFrais.Commands.ArchiverPeriodeFrais;

public sealed record ArchiverPeriodeFraisCommand(Guid EtablissementId, Guid PeriodeFraisId, Guid? UtilisateurId) : IRequest<Unit>;
