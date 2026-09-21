using FluentValidation;

namespace GenieSoft.Application.AnneesScolaires.Commands.ModifierAnneeScolaire;

public sealed class ModifierAnneeScolaireValidator : AbstractValidator<ModifierAnneeScolaireCommand>
{
    public ModifierAnneeScolaireValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.AnneeScolaireId).NotEmpty();
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DateFin).GreaterThan(x => x.DateDebut);
    }
}
