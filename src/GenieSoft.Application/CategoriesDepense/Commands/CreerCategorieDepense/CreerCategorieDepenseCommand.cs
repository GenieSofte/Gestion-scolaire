using MediatR;

namespace GenieSoft.Application.CategoriesDepense.Commands.CreerCategorieDepense;

public sealed record CreerCategorieDepenseCommand(string Nom, bool Systeme, Guid? EtablissementId) : IRequest<Guid>;
