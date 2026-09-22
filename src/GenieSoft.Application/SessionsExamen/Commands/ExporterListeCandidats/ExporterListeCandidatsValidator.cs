using FluentValidation;

namespace GenieSoft.Application.SessionsExamen.Commands.ExporterListeCandidats;

public sealed class ExporterListeCandidatsValidator : AbstractValidator<ExporterListeCandidatsCommand>
{
    public ExporterListeCandidatsValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.SessionExamenId).NotEmpty();
    }
}
