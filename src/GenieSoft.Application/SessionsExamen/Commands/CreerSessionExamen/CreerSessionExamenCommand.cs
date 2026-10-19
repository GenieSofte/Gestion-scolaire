using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.CreerSessionExamen;

public sealed record CreerSessionExamenCommand(
    Guid EtablissementId,
    TypeExamen Type,
    Guid AnneeScolaireId,
    IReadOnlyList<Guid> ClasseIds,
    Guid? UtilisateurId = null) : IRequest<Guid>;
