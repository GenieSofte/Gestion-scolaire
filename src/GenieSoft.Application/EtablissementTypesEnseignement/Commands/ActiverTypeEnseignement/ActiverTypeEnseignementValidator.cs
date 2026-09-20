using FluentValidation;

namespace GenieSoft.Application.EtablissementTypesEnseignement.Commands.ActiverTypeEnseignement;

public sealed class ActiverTypeEnseignementValidator : AbstractValidator<ActiverTypeEnseignementCommand>
{
    public ActiverTypeEnseignementValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.TypeEnseignement).IsInEnum();
    }
}
