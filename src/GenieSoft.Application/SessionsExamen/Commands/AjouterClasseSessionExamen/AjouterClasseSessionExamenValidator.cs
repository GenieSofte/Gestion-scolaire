using FluentValidation;

namespace GenieSoft.Application.SessionsExamen.Commands.AjouterClasseSessionExamen;

public sealed class AjouterClasseSessionExamenValidator : AbstractValidator<AjouterClasseSessionExamenCommand>
{
    public AjouterClasseSessionExamenValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.SessionExamenId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
    }
}
