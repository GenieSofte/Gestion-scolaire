using FluentValidation;

namespace GenieSoft.Application.AlertesAbsence.Commands.CreerAlerteAbsence;

public sealed class CreerAlerteAbsenceValidator : AbstractValidator<CreerAlerteAbsenceCommand>
{
    public CreerAlerteAbsenceValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
    }
}
