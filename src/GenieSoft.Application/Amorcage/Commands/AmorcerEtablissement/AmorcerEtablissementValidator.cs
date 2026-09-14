using FluentValidation;

namespace GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;

public sealed class AmorcerEtablissementValidator : AbstractValidator<AmorcerEtablissementCommand>
{
    public AmorcerEtablissementValidator()
    {
        RuleFor(x => x.CodePays).NotEmpty();
        RuleFor(x => x.NomEtablissement).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NomUtilisateurAdmin).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MotDePasseAdmin).NotEmpty().MinimumLength(12);
        RuleFor(x => x.NomCompletAdmin).NotEmpty().MaximumLength(200);
    }
}
