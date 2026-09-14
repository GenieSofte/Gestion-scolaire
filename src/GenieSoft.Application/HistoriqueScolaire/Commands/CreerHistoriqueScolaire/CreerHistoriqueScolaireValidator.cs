using FluentValidation;

namespace GenieSoft.Application.HistoriqueScolaire.Commands.CreerHistoriqueScolaire;

public sealed class CreerHistoriqueScolaireValidator : AbstractValidator<CreerHistoriqueScolaireCommand>
{
    public CreerHistoriqueScolaireValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.AnneeScolaire).NotEmpty().MaximumLength(20);
        RuleFor(x => x.NomEtablissement).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NiveauClasse).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Decision).MaximumLength(200);
    }
}
