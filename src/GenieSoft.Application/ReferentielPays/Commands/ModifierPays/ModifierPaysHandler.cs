using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.ReferentielPays.Common;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.ReferentielPays.Commands.ModifierPays;

/// <summary>Le pays est une ligne système qui ne descend pas vers les postes : la nouvelle fiche est recopiée dans chaque
/// établissement du pays, dont la ligne, elle, se synchronise. Les mentions officielles choisies par les écoles ne sont pas
/// touchées.</summary>
public sealed class ModifierPaysHandler : IRequestHandler<ModifierPaysCommand, int>
{
    private readonly IPaysRepository _pays;
    private readonly IEtablissementsParPaysRepository _etablissements;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierPaysHandler(IPaysRepository pays, IEtablissementsParPaysRepository etablissements, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _pays = pays;
        _etablissements = etablissements;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<int> Handle(ModifierPaysCommand request, CancellationToken ct)
    {
        var pays = await _pays.ObtenirParCodeAsync(CodePays.Normaliser(request.Code), ct)
            ?? throw new RessourceReferenceeIntrouvableException("pays");

        var maintenant = _horloge.Maintenant;
        pays.Modifier(request.Fiche, maintenant);

        var etablissements = await _etablissements.ObtenirParPaysAsync(pays.Id, ct);
        foreach (var etablissement in etablissements)
            etablissement.AppliquerPays(pays, initialiserMentions: false, maintenant);

        await _uow.EnregistrerAsync(ct);
        return etablissements.Count;
    }
}
