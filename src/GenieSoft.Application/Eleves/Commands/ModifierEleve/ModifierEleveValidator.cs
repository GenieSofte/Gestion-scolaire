using FluentValidation;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Application.Eleves.Commands.ModifierEleve;

public sealed class ModifierEleveValidator : AbstractValidator<ModifierEleveCommand>
{
    public ModifierEleveValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.Prenom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Sexe).MaximumLength(10);
        RuleFor(x => x.LieuNaissance).MaximumLength(100);
        RuleFor(x => x.EtablissementPrecedent).MaximumLength(150);
        RuleFor(x => x.PhotoNomFichier).MaximumLength(260);
        RuleFor(x => x.Adresse).MaximumLength(Eleve.LongueurAdresseMax);
    }
}
