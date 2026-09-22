using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;

public sealed class ReinitialiserMotDePasseValidator : AbstractValidator<ReinitialiserMotDePasseCommand>
{
    public ReinitialiserMotDePasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.UtilisateurCibleId).NotEmpty();
        RuleFor(x => x.AdministrateurId).NotEmpty();
        RuleFor(x => x.MotDePasseTemporaire).NotEmpty().MinimumLength(12);
    }
}
