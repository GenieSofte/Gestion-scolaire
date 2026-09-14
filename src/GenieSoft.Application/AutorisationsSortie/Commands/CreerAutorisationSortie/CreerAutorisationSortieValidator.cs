using FluentValidation;

namespace GenieSoft.Application.AutorisationsSortie.Commands.CreerAutorisationSortie;

public sealed class CreerAutorisationSortieValidator : AbstractValidator<CreerAutorisationSortieCommand>
{
    public CreerAutorisationSortieValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.NomPersonneAutorisee).NotEmpty().MaximumLength(150);
    }
}
