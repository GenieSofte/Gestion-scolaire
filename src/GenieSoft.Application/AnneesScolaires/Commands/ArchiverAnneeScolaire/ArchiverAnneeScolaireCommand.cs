using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.ArchiverAnneeScolaire;

public sealed record ArchiverAnneeScolaireCommand(Guid EtablissementId, Guid AnneeScolaireId, Guid? UtilisateurId) : IRequest<Unit>;
