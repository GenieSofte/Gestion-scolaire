using FluentValidation;

namespace GenieSoft.Application.SessionsExamen.Commands.EnregistrerResultatCandidat;

public sealed class EnregistrerResultatCandidatValidator : AbstractValidator<EnregistrerResultatCandidatCommand>
{
    public EnregistrerResultatCandidatValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.SessionExamenId).NotEmpty();
        RuleFor(x => x.CandidatExamenId).NotEmpty();
    }
}
