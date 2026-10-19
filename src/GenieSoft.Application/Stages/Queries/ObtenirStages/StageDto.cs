namespace GenieSoft.Application.Stages.Queries.ObtenirStages;

public sealed record StageDto(
    Guid Id,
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
    DateTime DateFin,
    decimal? NoteFinale,
    decimal NoteSur,
    string? Appreciation,
    bool EstSupprime = false);
