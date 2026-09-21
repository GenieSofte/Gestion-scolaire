using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerMotDePasse;

public sealed class ChangerMotDePasseValidator : AbstractValidator<ChangerMotDePasseCommand>
{
    public ChangerMotDePasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.UtilisateurId).NotEmpty();
        RuleFor(x => x.MotDePasseActuel).NotEmpty();
        RuleFor(x => x.NouveauMotDePasse).NotEmpty().MinimumLength(12);
    }
}
