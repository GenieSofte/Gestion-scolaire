using FluentValidation;

namespace GenieSoft.Application.DocumentsGeneres.Commands.SupprimerDocumentGenere;

public sealed class SupprimerDocumentGenereValidator : AbstractValidator<SupprimerDocumentGenereCommand>
{
    public SupprimerDocumentGenereValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.DocumentId).NotEmpty();
    }
}
