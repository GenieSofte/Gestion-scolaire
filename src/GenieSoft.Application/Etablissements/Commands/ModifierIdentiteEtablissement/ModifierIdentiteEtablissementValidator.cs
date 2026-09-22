using FluentValidation;

namespace GenieSoft.Application.Etablissements.Commands.ModifierIdentiteEtablissement;

public sealed class ModifierIdentiteEtablissementValidator : AbstractValidator<ModifierIdentiteEtablissementCommand>
{
    public ModifierIdentiteEtablissementValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Ville).MaximumLength(100);
        RuleFor(x => x.Region).MaximumLength(100);
        RuleFor(x => x.Telephone).MaximumLength(30);
        RuleFor(x => x.Email).MaximumLength(150).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.LogoUrl).MaximumLength(500);
        RuleFor(x => x.NomSignataire).MaximumLength(150);
        RuleFor(x => x.FonctionSignataire).MaximumLength(150);
        RuleFor(x => x.NumeroAgrement).MaximumLength(100);
    }
}
