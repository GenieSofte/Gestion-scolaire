using FluentValidation;

namespace GenieSoft.Application.Stages.Commands.ModifierStage;

public sealed class ModifierStageValidator : AbstractValidator<ModifierStageCommand>
{
    public ModifierStageValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.StageId).NotEmpty();
        RuleFor(x => x.NomEntreprise).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AdresseEntreprise).MaximumLength(300);
        RuleFor(x => x.ThemeStage).NotEmpty().MaximumLength(300);
        RuleFor(x => x.EnseignantTuteurId).NotEmpty();
        RuleFor(x => x.NomMaitreStage).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TelephoneMaitreStage).MaximumLength(30);
        RuleFor(x => x.EmailMaitreStage).MaximumLength(200).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.EmailMaitreStage));
        RuleFor(x => x.DateFin).GreaterThan(x => x.DateDebut);
        RuleFor(x => x.NoteFinale).GreaterThanOrEqualTo(0).When(x => x.NoteFinale.HasValue);
    }
}
