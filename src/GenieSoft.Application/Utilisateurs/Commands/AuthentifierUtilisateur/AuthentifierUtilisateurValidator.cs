using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;

public sealed class AuthentifierUtilisateurValidator : AbstractValidator<AuthentifierUtilisateurCommand>
{
    public AuthentifierUtilisateurValidator()
    {
        // AUDIT Z11 : bornes larges (les anciens comptes ont pu choisir plus long que la règle actuelle), mais un texte énorme ne
        // déclenche plus un hachage coûteux.
        RuleFor(x => x.NomUtilisateur).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MotDePasse).NotEmpty().MaximumLength(1024);
        RuleFor(x => x.EtablissementId).NotEmpty();
    }
}
