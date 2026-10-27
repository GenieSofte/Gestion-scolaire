using FluentValidation;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Application.Enseignants.Commands.DeposerDocumentEnseignant;

public sealed class DeposerDocumentEnseignantValidator : AbstractValidator<DeposerDocumentEnseignantCommand>
{
    public DeposerDocumentEnseignantValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EnseignantId).NotEmpty();
        RuleFor(x => x.Type).NotEmpty().MaximumLength(50);
        // Borne large : le nom est ensuite nettoyé et raccourci à 255 caractères par le domaine (ReglesDocumentEnseignant.NettoyerNom).
        RuleFor(x => x.NomFichier).NotEmpty().MaximumLength(1024);
        RuleFor(x => x.Contenu).NotEmpty().Must(c => c.Length <= ReglesDocumentEnseignant.TailleMaxOctets)
            .WithMessage("Le fichier ne doit pas dépasser 10 Mo.");
    }
}
