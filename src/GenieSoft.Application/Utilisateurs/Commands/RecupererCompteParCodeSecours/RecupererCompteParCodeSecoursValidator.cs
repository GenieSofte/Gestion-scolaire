using FluentValidation;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Application.Utilisateurs.Commands.RecupererCompteParCodeSecours;

public sealed class RecupererCompteParCodeSecoursValidator : AbstractValidator<RecupererCompteParCodeSecoursCommand>
{
    public RecupererCompteParCodeSecoursValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.NomUtilisateur).NotEmpty().WithMessage("Saisissez votre identifiant.").MaximumLength(100);
        RuleFor(x => x.CodeSecours).NotEmpty().WithMessage("Saisissez un de vos codes de secours.").MaximumLength(40);
        RuleFor(x => x.NouveauMotDePasse).NotEmpty().WithMessage("Saisissez un nouveau mot de passe.").MaximumLength(ReglesMotDePasse.LongueurMax);
    }
}
