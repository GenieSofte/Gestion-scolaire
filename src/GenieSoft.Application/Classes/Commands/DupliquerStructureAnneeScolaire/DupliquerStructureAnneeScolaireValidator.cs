using FluentValidation;

namespace GenieSoft.Application.Classes.Commands.DupliquerStructureAnneeScolaire;

public sealed class DupliquerStructureAnneeScolaireValidator : AbstractValidator<DupliquerStructureAnneeScolaireCommand>
{
    public DupliquerStructureAnneeScolaireValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.AnneeSourceId).NotEmpty();
        RuleFor(x => x.AnneeCibleId).NotEmpty();
        RuleFor(x => x.AnneeCibleId).NotEqual(x => x.AnneeSourceId)
            .WithMessage("L'année scolaire cible doit être différente de l'année source.");
    }
}
