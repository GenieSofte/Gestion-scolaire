using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;

public sealed class CreerUtilisateurValidator : AbstractValidator<CreerUtilisateurCommand>
{
    public CreerUtilisateurValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.NomUtilisateur).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MotDePasse).NotEmpty().MinimumLength(12);
        RuleFor(x => x.NomComplet).NotEmpty().MaximumLength(200);
    }
}
