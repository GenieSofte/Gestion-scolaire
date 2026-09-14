namespace GenieSoft.Application.SynthesesPeriodeEleve.Queries.ObtenirSynthesesPeriode;

public sealed record SynthesePeriodeEleveDto(
    Guid Id, Guid EleveId, Guid PeriodeId, Guid ClasseId, IReadOnlyDictionary<Guid, decimal> MoyennesMatieres,
    decimal? MoyenneGenerale, int? Rang, int? EffectifClasse);
