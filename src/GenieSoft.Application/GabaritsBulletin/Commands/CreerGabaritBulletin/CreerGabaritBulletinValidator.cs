using FluentValidation;

namespace GenieSoft.Application.GabaritsBulletin.Commands.CreerGabaritBulletin;

public sealed class CreerGabaritBulletinValidator : AbstractValidator<CreerGabaritBulletinCommand>
{
    public CreerGabaritBulletinValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
    }
}
