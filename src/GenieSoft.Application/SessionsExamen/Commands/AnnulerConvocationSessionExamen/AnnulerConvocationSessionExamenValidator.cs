using FluentValidation;

namespace GenieSoft.Application.SessionsExamen.Commands.AnnulerConvocationSessionExamen;

public sealed class AnnulerConvocationSessionExamenValidator : AbstractValidator<AnnulerConvocationSessionExamenCommand>
{
    public AnnulerConvocationSessionExamenValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.SessionExamenId).NotEmpty();
    }
}
