using FluentValidation;

namespace GenieSoft.Application.TypesFrais.Commands.ArchiverTypeFrais;

public sealed class ArchiverTypeFraisValidator : AbstractValidator<ArchiverTypeFraisCommand>
{
    public ArchiverTypeFraisValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.TypeFraisId).NotEmpty();
    }
}
