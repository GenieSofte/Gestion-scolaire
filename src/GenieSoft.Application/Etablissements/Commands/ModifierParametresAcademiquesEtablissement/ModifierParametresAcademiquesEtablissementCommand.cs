using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.ModifierParametresAcademiquesEtablissement;

public sealed record ModifierParametresAcademiquesEtablissementCommand(
    Guid EtablissementId, decimal SeuilMoyennePassage, int DelaiJustificationAbsenceJours, int CapaciteMaxClasse,
    bool BlocageBulletinSiImpaye, bool GenerationMatriculeAutomatique, decimal? NoteConduiteParDefaut = null,
    decimal? CoefficientConduite = null) : IRequest<Unit>;
