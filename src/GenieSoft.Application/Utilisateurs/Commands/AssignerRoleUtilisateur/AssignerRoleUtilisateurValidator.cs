using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.AssignerRoleUtilisateur;

public sealed class AssignerRoleUtilisateurValidator : AbstractValidator<AssignerRoleUtilisateurCommand>
{
    public AssignerRoleUtilisateurValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.UtilisateurId).NotEmpty();
        RuleFor(x => x.RoleId).NotEmpty();
    }
}
