using FluentValidation;

namespace GenieSoft.Application.SessionsExamen.Commands.CreerSessionExamen;

public sealed class CreerSessionExamenValidator : AbstractValidator<CreerSessionExamenCommand>
{
    public CreerSessionExamenValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.AnneeScolaireId).NotEmpty();
        RuleFor(x => x.ClasseIds).NotEmpty().WithMessage("Sélectionnez au moins une classe.");
    }
}
