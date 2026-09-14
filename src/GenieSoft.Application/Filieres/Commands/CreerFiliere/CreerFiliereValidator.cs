using FluentValidation;

namespace GenieSoft.Application.Filieres.Commands.CreerFiliere;

public sealed class CreerFiliereValidator : AbstractValidator<CreerFiliereCommand>
{
    public CreerFiliereValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
        RuleFor(x => x.TypeFiliereId).NotEmpty();
    }
}
