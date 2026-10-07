using MediatR;

namespace GenieSoft.Application.CategoriesDepense.Commands.ArchiverCategorieDepense;

public sealed record ArchiverCategorieDepenseCommand(Guid EtablissementId, Guid CategorieDepenseId, Guid? UtilisateurId) : IRequest<Unit>;
