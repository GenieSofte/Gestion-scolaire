using FluentValidation;

namespace GenieSoft.Application.ModesPaiement.Commands.ArchiverModePaiement;

public sealed class ArchiverModePaiementValidator : AbstractValidator<ArchiverModePaiementCommand>
{
    public ArchiverModePaiementValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.ModePaiementId).NotEmpty();
    }
}
