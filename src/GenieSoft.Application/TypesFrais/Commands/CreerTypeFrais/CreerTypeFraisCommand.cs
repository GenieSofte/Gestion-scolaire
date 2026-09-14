using MediatR;

namespace GenieSoft.Application.TypesFrais.Commands.CreerTypeFrais;

public sealed record CreerTypeFraisCommand(
    string Nom, string? Code, bool Obligatoire, bool Recurrent, decimal? MontantDefaut, bool Systeme, Guid? EtablissementId) : IRequest<Guid>;
