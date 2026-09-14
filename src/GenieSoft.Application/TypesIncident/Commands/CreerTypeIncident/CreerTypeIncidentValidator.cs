using FluentValidation;

namespace GenieSoft.Application.TypesIncident.Commands.CreerTypeIncident;

public sealed class CreerTypeIncidentValidator : AbstractValidator<CreerTypeIncidentCommand>
{
    public CreerTypeIncidentValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
    }
}
