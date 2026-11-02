using FluentValidation;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Application.Enseignants.Commands.ModifierEnseignant;

public sealed class ModifierEnseignantValidator : AbstractValidator<ModifierEnseignantCommand>
{
    public ModifierEnseignantValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EnseignantId).NotEmpty();
        RuleFor(x => x.Prenom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.StatutEnseignantId).NotEmpty();
        RuleFor(x => x.Sexe).MaximumLength(10);
        RuleFor(x => x.Telephone).MaximumLength(30);
        RuleFor(x => x.Qualification).MaximumLength(100);
        RuleFor(x => x.Specialite).MaximumLength(100);
        RuleFor(x => x.Email).MaximumLength(150).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.NumeroCarteIdentite).MaximumLength(50);
        RuleFor(x => x.AnneesExperience).InclusiveBetween(0, Enseignant.AnneesExperienceMax);
    }
}
