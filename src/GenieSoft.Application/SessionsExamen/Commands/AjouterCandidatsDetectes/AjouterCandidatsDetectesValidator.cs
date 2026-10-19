using FluentValidation;

namespace GenieSoft.Application.SessionsExamen.Commands.AjouterCandidatsDetectes;

public sealed class AjouterCandidatsDetectesValidator : AbstractValidator<AjouterCandidatsDetectesCommand>
{
    public AjouterCandidatsDetectesValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.SessionExamenId).NotEmpty();
    }
}
