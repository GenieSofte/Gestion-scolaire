using FluentValidation;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;

public sealed class AmorcerEtablissementValidator : AbstractValidator<AmorcerEtablissementCommand>
{
    public AmorcerEtablissementValidator()
    {
        RuleFor(x => x.CodePays).NotEmpty();
        RuleFor(x => x.NomEtablissement).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NomUtilisateurAdmin).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MotDePasseAdmin).NotEmpty().MinimumLength(12);
        // AUDIT Z4 : la règle commune (mots de passe évidents, identifiant, longueur maximale), annoncée pour l'amorçage mais jamais appliquée.
        RuleFor(x => x).Custom((c, contexte) =>
        {
            foreach (var erreur in ReglesMotDePasse.Valider(c.MotDePasseAdmin, identifiant: c.NomUtilisateurAdmin, sujet: "Le mot de passe").Erreurs)
                contexte.AddFailure(nameof(c.MotDePasseAdmin), erreur.Message);
        });
        RuleFor(x => x.NomCompletAdmin).NotEmpty().MaximumLength(200);
    }
}
