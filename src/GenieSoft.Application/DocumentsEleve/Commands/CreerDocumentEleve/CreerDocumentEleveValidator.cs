using FluentValidation;

namespace GenieSoft.Application.DocumentsEleve.Commands.CreerDocumentEleve;

public sealed class CreerDocumentEleveValidator : AbstractValidator<CreerDocumentEleveCommand>
{
    public CreerDocumentEleveValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.TypeDocumentId).NotEmpty();
        RuleFor(x => x.CheminFichier).MaximumLength(500);
    }
}
