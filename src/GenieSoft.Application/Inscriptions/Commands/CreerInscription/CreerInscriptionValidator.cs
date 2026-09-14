using FluentValidation;

namespace GenieSoft.Application.Inscriptions.Commands.CreerInscription;

public sealed class CreerInscriptionValidator : AbstractValidator<CreerInscriptionCommand>
{
    public CreerInscriptionValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.AnneeScolaireId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
        RuleFor(x => x.TypeInscription).IsInEnum();
    }
}
