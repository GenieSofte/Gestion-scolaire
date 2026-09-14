using MediatR;

namespace GenieSoft.Application.GabaritsBulletin.Commands.CreerGabaritBulletin;

public sealed record CreerGabaritBulletinCommand(
    string Nom, string? EnteteHtml, string? PiedPageHtml, string? ConfigurationMisePage, bool ParDefaut,
    bool Systeme, Guid? EtablissementId, bool ValidationAvantPublication) : IRequest<Guid>;
