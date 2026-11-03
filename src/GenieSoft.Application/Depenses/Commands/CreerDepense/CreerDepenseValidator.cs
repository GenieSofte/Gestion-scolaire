using FluentValidation;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Application.Depenses.Commands.CreerDepense;

public sealed class CreerDepenseValidator : AbstractValidator<CreerDepenseCommand>
{
    public CreerDepenseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.CategorieDepenseId).NotEmpty();
        RuleFor(x => x.ModePaiementId).NotEmpty();
        RuleFor(x => x.Montant).GreaterThan(0).LessThanOrEqualTo(9_999_999_999.99m);
        RuleFor(x => x.DateDepense).NotEmpty().LessThanOrEqualTo(_ => DateTime.UtcNow.AddDays(1))
            .WithMessage("La date de la dépense ne peut pas être dans le futur.");
        RuleFor(x => x.Fournisseur).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ReferenceFacture).MaximumLength(50);
        RuleFor(x => x.CheminJustificatif).MaximumLength(500);
        RuleFor(x => x.Description).MaximumLength(250);
        RuleFor(x => x.NombreHeures).InclusiveBetween(0, Depense.NombreHeuresMax).When(x => x.NombreHeures.HasValue);
    }
}
