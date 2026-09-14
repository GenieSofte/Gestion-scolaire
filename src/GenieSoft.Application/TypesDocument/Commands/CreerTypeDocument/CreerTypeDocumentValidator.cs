using FluentValidation;

namespace GenieSoft.Application.TypesDocument.Commands.CreerTypeDocument;

public sealed class CreerTypeDocumentValidator : AbstractValidator<CreerTypeDocumentCommand>
{
    public CreerTypeDocumentValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
    }
}
