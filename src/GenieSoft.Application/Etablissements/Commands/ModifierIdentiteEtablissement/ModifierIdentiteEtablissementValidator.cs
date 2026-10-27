using FluentValidation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Regles;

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

        When(x => x.Mentions is not null, () =>
        {
            RuleFor(x => x.Mentions!.IntituleEtat).NotEmpty()
                .WithMessage("L'intitulé officiel de l'État est obligatoire (ex. « République du Niger ») : il figure en tête des documents officiels.")
                .MaximumLength(Pays.LongueurIntituleEtat);
            RuleFor(x => x.Mentions!.DeviseNationale).MaximumLength(Pays.LongueurDeviseNationale);
            RuleFor(x => x.Mentions!.MinistereGeneral).MaximumLength(Pays.LongueurMinistere);
            RuleFor(x => x.Mentions!.MinistereProfessionnel).MaximumLength(Pays.LongueurMinistere);
            RuleFor(x => x.Mentions!.DirectionRegionale).MaximumLength(Etablissement.LongueurDirectionRegionale);
        });

        RuleFor(x => x.CouleurCarte)
            .Must(couleur => CouleursCarteScolaire.Reconnaitre(couleur) is not null)
            .When(x => !string.IsNullOrWhiteSpace(x.CouleurCarte))
            .WithMessage("La couleur de la carte doit être l'une des six teintes proposées (vert, bleu nuit, bordeaux, terre, ardoise, indigo).");
    }
}
