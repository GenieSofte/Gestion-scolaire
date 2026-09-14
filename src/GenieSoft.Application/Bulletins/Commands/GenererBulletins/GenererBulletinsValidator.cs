using FluentValidation;

namespace GenieSoft.Application.Bulletins.Commands.GenererBulletins;

public sealed class GenererBulletinsValidator : AbstractValidator<GenererBulletinsCommand>
{
    public GenererBulletinsValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
        RuleFor(x => x.PeriodeId).NotEmpty();
    }
}
