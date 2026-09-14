using FluentValidation;

namespace GenieSoft.Application.Bulletins.Commands.PublierBulletin;

public sealed class PublierBulletinValidator : AbstractValidator<PublierBulletinCommand>
{
    public PublierBulletinValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.BulletinId).NotEmpty();
        RuleFor(x => x.CommentaireDirection).MaximumLength(1000);
        RuleFor(x => x.Decision).MaximumLength(500);
    }
}
