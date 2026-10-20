using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Bulletins.Queries.ObtenirBulletins;

public sealed class ObtenirBulletinsHandler : IRequestHandler<ObtenirBulletinsQuery, IReadOnlyList<BulletinDto>>
{
    private readonly IBulletinRepository _bulletins;
    private readonly ILigneBulletinRepository _lignesBulletin;
    private readonly ISyntheseBulletinRepository _synthesesBulletin;

    public ObtenirBulletinsHandler(IBulletinRepository bulletins, ILigneBulletinRepository lignesBulletin, ISyntheseBulletinRepository synthesesBulletin)
    {
        _bulletins = bulletins;
        _lignesBulletin = lignesBulletin;
        _synthesesBulletin = synthesesBulletin;
    }

    public async Task<IReadOnlyList<BulletinDto>> Handle(ObtenirBulletinsQuery request, CancellationToken ct)
    {
        var bulletins = (await _bulletins.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(b => !request.ClasseId.HasValue || b.ClasseId == request.ClasseId)
            .Where(b => !request.PeriodeId.HasValue || b.PeriodeId == request.PeriodeId)
            .Where(b => !request.EleveId.HasValue || b.EleveId == request.EleveId)
            .ToList();

        var lignesParBulletin = (await _lignesBulletin.ObtenirTousAsync(request.EtablissementId, ct))
            .GroupBy(l => l.BulletinId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var synthesesParBulletin = (await _synthesesBulletin.ObtenirTousAsync(request.EtablissementId, ct))
            .ToDictionary(s => s.BulletinId);

        return bulletins.Select(b => new BulletinDto(
            b.Id, b.InscriptionId, b.PeriodeId, b.EleveId, b.ClasseId, b.Version, b.Statut,
            (lignesParBulletin.TryGetValue(b.Id, out var lignes) ? lignes : new List<LigneBulletin>())
                .Select(l => new LigneBulletinDto(l.Id, l.MatiereId, l.NomMatiere, l.Coefficient, l.NomEnseignant, l.MoyenneEleve, l.MoyenneClasse, l.RangMatiere, l.Appreciation))
                .ToList(),
            synthesesParBulletin.TryGetValue(b.Id, out var synthese)
                ? new SyntheseBulletinDto(synthese.Id, synthese.MoyenneGenerale, synthese.MoyenneClasse, synthese.Rang, synthese.EffectifClasse, synthese.CommentaireDirection, synthese.Decision)
                : null,
            b.GabaritBulletinId))
            .ToList();
    }
}
