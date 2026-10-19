using FluentValidation;

namespace GenieSoft.Application.SessionsExamen.Commands.AnnulerTransmissionSessionExamen;

public sealed class AnnulerTransmissionSessionExamenValidator : AbstractValidator<AnnulerTransmissionSessionExamenCommand>
{
    public AnnulerTransmissionSessionExamenValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.SessionExamenId).NotEmpty();
    }
}
