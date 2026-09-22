using MediatR;

namespace GenieSoft.Application.Stages.Commands.ModifierStage;

public sealed record ModifierStageCommand(
    Guid EtablissementId,
    Guid StageId,
    string NomEntreprise,
    string? AdresseEntreprise,
    string ThemeStage,
    Guid EnseignantTuteurId,
    string NomMaitreStage,
    string? TelephoneMaitreStage,
    string? EmailMaitreStage,
    DateTime DateDebut,
    DateTime DateFin,
    decimal? NoteFinale,
    string? Appreciation) : IRequest<Unit>;
