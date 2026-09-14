using MediatR;

namespace GenieSoft.Application.AutorisationsSortie.Commands.CreerAutorisationSortie;

public sealed record CreerAutorisationSortieCommand(
    Guid EtablissementId,
    Guid EleveId,
    DateTime Date,
    string NomPersonneAutorisee,
    TimeSpan? HeureDebut,
    TimeSpan? HeureFin,
    string? Motif,
    string? TelephonePersonneAutorisee,
    bool ConsentementParentPapier,
    Guid? EnregistrePar) : IRequest<Guid>;
