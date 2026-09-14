using FluentValidation;

namespace GenieSoft.Application.Sanctions.Commands.CreerSanction;

public sealed class CreerSanctionValidator : AbstractValidator<CreerSanctionCommand>
{
    public CreerSanctionValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.IncidentId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.TypeSanctionId).NotEmpty();
    }
}
