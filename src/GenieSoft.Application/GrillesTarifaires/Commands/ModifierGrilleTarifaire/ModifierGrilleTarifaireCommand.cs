using MediatR;

namespace GenieSoft.Application.GrillesTarifaires.Commands.ModifierGrilleTarifaire;

public sealed record ModifierGrilleTarifaireCommand(Guid EtablissementId, Guid GrilleTarifaireId, decimal Montant) : IRequest<Unit>;
