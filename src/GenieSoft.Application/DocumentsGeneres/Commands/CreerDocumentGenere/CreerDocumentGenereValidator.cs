using FluentValidation;

namespace GenieSoft.Application.DocumentsGeneres.Commands.CreerDocumentGenere;

public sealed class CreerDocumentGenereValidator : AbstractValidator<CreerDocumentGenereCommand>
{
    public CreerDocumentGenereValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.TypeDocument).NotEmpty().MaximumLength(100);
    }
}
