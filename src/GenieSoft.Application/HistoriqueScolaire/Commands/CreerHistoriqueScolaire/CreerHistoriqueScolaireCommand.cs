using MediatR;

namespace GenieSoft.Application.HistoriqueScolaire.Commands.CreerHistoriqueScolaire;

public sealed record CreerHistoriqueScolaireCommand(
    Guid EtablissementId,
    Guid EleveId,
    string AnneeScolaire,
    string NomEtablissement,
    string NiveauClasse,
    decimal? MoyenneGenerale,
    int? Rang,
    string? Decision) : IRequest<Guid>;
