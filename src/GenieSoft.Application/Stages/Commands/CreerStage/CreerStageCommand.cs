using MediatR;

namespace GenieSoft.Application.Stages.Commands.CreerStage;

public sealed record CreerStageCommand(
    Guid EtablissementId,
    Guid EleveId,
    Guid ClasseId,
    Guid AnneeScolaireId,
    string NomEntreprise,
    string? AdresseEntreprise,
    string ThemeStage,
    Guid EnseignantTuteurId,
    string NomMaitreStage,
    string? TelephoneMaitreStage,
    string? EmailMaitreStage,
    DateTime DateDebut,
    DateTime DateFin) : IRequest<Guid>;
