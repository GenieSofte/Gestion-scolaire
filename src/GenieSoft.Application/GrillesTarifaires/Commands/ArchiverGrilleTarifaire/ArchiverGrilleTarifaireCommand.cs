using MediatR;

namespace GenieSoft.Application.GrillesTarifaires.Commands.ArchiverGrilleTarifaire;

public sealed record ArchiverGrilleTarifaireCommand(Guid EtablissementId, Guid GrilleTarifaireId, Guid? UtilisateurId) : IRequest<Unit>;
