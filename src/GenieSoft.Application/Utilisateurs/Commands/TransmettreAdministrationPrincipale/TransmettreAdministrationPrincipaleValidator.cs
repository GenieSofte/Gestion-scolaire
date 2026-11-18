using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.TransmettreAdministrationPrincipale;

public sealed class TransmettreAdministrationPrincipaleValidator : AbstractValidator<TransmettreAdministrationPrincipaleCommand>
{
    public TransmettreAdministrationPrincipaleValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.ActeurId).NotEmpty();
        RuleFor(x => x.SuccesseurId).NotEmpty().NotEqual(x => x.ActeurId).WithMessage("Choisissez un autre administrateur que vous-même.");
        RuleFor(x => x.MotDePasse).NotEmpty().WithMessage("Saisissez votre mot de passe pour confirmer.");
    }
}
