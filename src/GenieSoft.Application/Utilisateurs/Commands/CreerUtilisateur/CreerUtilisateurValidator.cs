using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;

public sealed class CreerUtilisateurValidator : AbstractValidator<CreerUtilisateurCommand>
{
    public CreerUtilisateurValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.NomUtilisateur).NotEmpty().MaximumLength(100);
        RuleFor(x => x.NomComplet).NotEmpty().MaximumLength(200);
        RuleFor(x => x.RoleId).NotEmpty().WithMessage("Le rôle est obligatoire.");
        RuleFor(x => x.Telephone).MaximumLength(30);
        RuleFor(x => x.Email).MaximumLength(200).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}
