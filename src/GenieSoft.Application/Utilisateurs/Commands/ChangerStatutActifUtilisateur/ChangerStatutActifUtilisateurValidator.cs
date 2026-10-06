using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerStatutActifUtilisateur;

public sealed class ChangerStatutActifUtilisateurValidator : AbstractValidator<ChangerStatutActifUtilisateurCommand>
{
    public ChangerStatutActifUtilisateurValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.UtilisateurId).NotEmpty();
    }
}
