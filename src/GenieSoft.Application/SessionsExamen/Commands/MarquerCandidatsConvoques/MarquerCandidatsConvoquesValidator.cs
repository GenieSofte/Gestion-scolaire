using FluentValidation;

namespace GenieSoft.Application.SessionsExamen.Commands.MarquerCandidatsConvoques;

public sealed class MarquerCandidatsConvoquesValidator : AbstractValidator<MarquerCandidatsConvoquesCommand>
{
    public MarquerCandidatsConvoquesValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.SessionExamenId).NotEmpty();
    }
}
