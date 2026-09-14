using MediatR;

namespace GenieSoft.Application.Tuteurs.Commands.CreerTuteur;

public sealed record CreerTuteurCommand(
    Guid EtablissementId,
    string Prenom,
    string Nom,
    string TelephonePrincipal,
    string? LienParente,
    string? TelephoneSecondaire,
    bool EstPayeur) : IRequest<Guid>;
