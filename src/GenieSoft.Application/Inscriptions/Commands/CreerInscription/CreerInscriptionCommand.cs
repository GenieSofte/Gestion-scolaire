using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.Inscriptions.Commands.CreerInscription;

public sealed record CreerInscriptionCommand(
    Guid EtablissementId, Guid EleveId, Guid AnneeScolaireId, Guid ClasseId, TypeInscription TypeInscription)
    : IRequest<Guid>;
