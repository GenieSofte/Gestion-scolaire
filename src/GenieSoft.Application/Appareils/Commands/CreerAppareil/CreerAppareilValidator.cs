using FluentValidation;

namespace GenieSoft.Application.Appareils.Commands.CreerAppareil;

public sealed class CreerAppareilValidator : AbstractValidator<CreerAppareilCommand>
{
    public CreerAppareilValidator()
    {
        RuleFor(x => x.AppareilId).NotEmpty();
        RuleFor(x => x.NomAppareil).NotEmpty().MaximumLength(150);
        RuleFor(x => x.TypeAppareil).NotEmpty().MaximumLength(50);
    }
}
