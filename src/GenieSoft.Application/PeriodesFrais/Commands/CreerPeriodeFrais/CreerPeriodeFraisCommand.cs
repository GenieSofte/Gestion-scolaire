using MediatR;

namespace GenieSoft.Application.PeriodesFrais.Commands.CreerPeriodeFrais;

public sealed record CreerPeriodeFraisCommand(string Code, string Libelle, bool Systeme, Guid? EtablissementId) : IRequest<Guid>;
