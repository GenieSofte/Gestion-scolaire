using FluentValidation;

namespace GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasseParSupport;

public sealed class ReinitialiserMotDePasseParSupportValidator : AbstractValidator<ReinitialiserMotDePasseParSupportCommand>
{
    public const int MotifLongueurMin = 10;
    public const int MotifLongueurMax = 300;

    public ReinitialiserMotDePasseParSupportValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.UtilisateurId).NotEmpty();
        RuleFor(x => x.Motif).Must(m => (m?.Trim().Length ?? 0) >= MotifLongueurMin)
            .WithMessage($"Le motif est obligatoire : dites pourquoi et comment l'identité a été vérifiée ({MotifLongueurMin} caractères au moins).")
            .MaximumLength(MotifLongueurMax).WithMessage($"Le motif ne doit pas dépasser {MotifLongueurMax} caractères.");
        RuleFor(x => x.Operateur).NotEmpty().MaximumLength(100);
    }
}
