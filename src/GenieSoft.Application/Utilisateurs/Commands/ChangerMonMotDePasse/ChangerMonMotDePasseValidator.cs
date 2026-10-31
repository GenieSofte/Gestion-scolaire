using FluentValidation;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerMonMotDePasse;

public sealed class ChangerMonMotDePasseValidator : AbstractValidator<ChangerMonMotDePasseCommand>
{
    public ChangerMonMotDePasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.UtilisateurId).NotEmpty();
        RuleFor(x => x.AncienMotDePasse).NotEmpty();
        RuleFor(x => x.NouveauMotDePasse).NotEmpty().MinimumLength(12);
        // AUDIT Z11 : le serveur applique la même règle que le poste ; un appel direct à l'API acceptait « passwordpassword ».
        RuleFor(x => x).Custom((c, contexte) =>
        {
            foreach (var erreur in ReglesMotDePasse.Valider(c.NouveauMotDePasse, c.AncienMotDePasse).Erreurs)
                contexte.AddFailure(nameof(c.NouveauMotDePasse), erreur.Message);
        });
    }
}
