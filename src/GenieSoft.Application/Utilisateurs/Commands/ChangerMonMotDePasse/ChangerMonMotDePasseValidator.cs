using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerMonMotDePasse;

public sealed class ChangerMonMotDePasseValidator : AbstractValidator<ChangerMonMotDePasseCommand>
{
    public ChangerMonMotDePasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.UtilisateurId).NotEmpty();
        RuleFor(x => x.AncienMotDePasse).NotEmpty();
        RuleFor(x => x.NouveauMotDePasse).NotEmpty().MinimumLength(12);
    }
}
