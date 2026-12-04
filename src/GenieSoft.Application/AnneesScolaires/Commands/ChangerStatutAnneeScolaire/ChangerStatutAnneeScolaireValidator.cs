using FluentValidation;

namespace GenieSoft.Application.AnneesScolaires.Commands.ChangerStatutAnneeScolaire;

public sealed class ChangerStatutAnneeScolaireValidator : AbstractValidator<ChangerStatutAnneeScolaireCommand>
{
    public ChangerStatutAnneeScolaireValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.AnneeScolaireId).NotEmpty();
        RuleFor(x => x.Action).IsInEnum();
        RuleFor(x => x.Motif).MaximumLength(500).WithMessage("Le motif ne doit pas dépasser 500 caractères.");
        RuleFor(x => x.Motif).Must(m => !string.IsNullOrWhiteSpace(m) && m.Trim().Length >= 5)
            .When(x => x.Action == ActionAnneeScolaire.Rouvrir)
            .WithMessage("Indiquez le motif de la réouverture (au moins 5 caractères).");
    }
}
