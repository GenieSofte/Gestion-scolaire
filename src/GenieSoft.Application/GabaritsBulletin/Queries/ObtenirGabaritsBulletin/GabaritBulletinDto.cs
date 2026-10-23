namespace GenieSoft.Application.GabaritsBulletin.Queries.ObtenirGabaritsBulletin;

public sealed record GabaritBulletinDto(
    Guid Id, string Nom, string? EnteteHtml, string? PiedPageHtml, string? ConfigurationMisePage,
    bool ParDefaut, bool Systeme, Guid? EtablissementId, bool ValidationAvantPublication,
    string? Definition = null, int Version = 1, Guid? FamilleId = null, bool Archive = false);
