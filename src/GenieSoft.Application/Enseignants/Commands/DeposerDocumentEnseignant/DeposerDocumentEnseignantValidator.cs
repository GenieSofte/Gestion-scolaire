using FluentValidation;

namespace GenieSoft.Application.Enseignants.Commands.DeposerDocumentEnseignant;

public sealed class DeposerDocumentEnseignantValidator : AbstractValidator<DeposerDocumentEnseignantCommand>
{
    private const int TailleMaxOctets = 10 * 1024 * 1024;

    public DeposerDocumentEnseignantValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EnseignantId).NotEmpty();
        RuleFor(x => x.Type).NotEmpty().MaximumLength(50);
        RuleFor(x => x.NomFichier).NotEmpty().MaximumLength(255);
        RuleFor(x => x.TypeContenu).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Contenu).NotEmpty().Must(c => c.Length <= TailleMaxOctets)
            .WithMessage("Le fichier ne doit pas dépasser 10 Mo.");
    }
}
