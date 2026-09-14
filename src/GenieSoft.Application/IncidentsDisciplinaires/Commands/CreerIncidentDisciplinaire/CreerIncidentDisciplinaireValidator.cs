using FluentValidation;

namespace GenieSoft.Application.IncidentsDisciplinaires.Commands.CreerIncidentDisciplinaire;

public sealed class CreerIncidentDisciplinaireValidator : AbstractValidator<CreerIncidentDisciplinaireCommand>
{
    public CreerIncidentDisciplinaireValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.TypeIncidentId).NotEmpty();
    }
}
