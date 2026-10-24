using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.GenererCodesSecours;

public sealed class GenererCodesSecoursValidator : AbstractValidator<GenererCodesSecoursCommand>
{
    public GenererCodesSecoursValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.UtilisateurId).NotEmpty();
        RuleFor(x => x.MotDePasseActuel).NotEmpty().WithMessage("Saisissez votre mot de passe pour générer de nouveaux codes.");
    }
}
