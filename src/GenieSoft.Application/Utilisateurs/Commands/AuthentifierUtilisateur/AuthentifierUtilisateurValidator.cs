using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;

public sealed class AuthentifierUtilisateurValidator : AbstractValidator<AuthentifierUtilisateurCommand>
{
    public AuthentifierUtilisateurValidator()
    {
        RuleFor(x => x.NomUtilisateur).NotEmpty();
        RuleFor(x => x.MotDePasse).NotEmpty();
        RuleFor(x => x.EtablissementId).NotEmpty();
    }
}
