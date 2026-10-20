using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Bulletins.Queries.ObtenirBulletins;

public sealed record LigneBulletinDto(
    Guid Id, Guid? MatiereId, string NomMatiere, decimal? Coefficient, string? NomEnseignant,
    decimal? MoyenneEleve, decimal? MoyenneClasse, int? RangMatiere, string? Appreciation);

public sealed record SyntheseBulletinDto(
    Guid Id, decimal? MoyenneGenerale, decimal? MoyenneClasse, int? Rang, int? EffectifClasse,
    string? CommentaireDirection, string? Decision);

public sealed record BulletinDto(
    Guid Id, Guid InscriptionId, Guid PeriodeId, Guid EleveId, Guid ClasseId, int Version, StatutBulletin Statut,
    IReadOnlyList<LigneBulletinDto> Lignes, SyntheseBulletinDto? Synthese, Guid? GabaritBulletinId = null);
