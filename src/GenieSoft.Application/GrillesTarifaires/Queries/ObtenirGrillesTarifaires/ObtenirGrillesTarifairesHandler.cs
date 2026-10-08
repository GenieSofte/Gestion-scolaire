using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.GrillesTarifaires.Queries.ObtenirGrillesTarifaires;

public sealed class ObtenirGrillesTarifairesHandler : IRequestHandler<ObtenirGrillesTarifairesQuery, IReadOnlyList<GrilleTarifaireDto>>
{
    private readonly IGrilleTarifaireRepository _grillesTarifaires;
    private readonly ITypeFraisRepository _typesFrais;
    private readonly IPeriodeFraisRepository _periodesFrais;
    private readonly INiveauClasseRepository _niveauxClasses;

    public ObtenirGrillesTarifairesHandler(
        IGrilleTarifaireRepository grillesTarifaires, ITypeFraisRepository typesFrais,
        IPeriodeFraisRepository periodesFrais, INiveauClasseRepository niveauxClasses)
    {
        _grillesTarifaires = grillesTarifaires;
        _typesFrais = typesFrais;
        _periodesFrais = periodesFrais;
        _niveauxClasses = niveauxClasses;
    }

    public async Task<IReadOnlyList<GrilleTarifaireDto>> Handle(ObtenirGrillesTarifairesQuery request, CancellationToken ct)
    {
        var grilles = await _grillesTarifaires.ObtenirToutesAsync(request.EtablissementId, ct);
        var typesFrais = await _typesFrais.ObtenirTousAsync(request.EtablissementId, ct);
        var periodesFrais = await _periodesFrais.ObtenirTousAsync(request.EtablissementId, ct);
        var niveauxClasses = await _niveauxClasses.ObtenirTousAsync(request.EtablissementId, ct);

        var typesFraisParId = typesFrais.ToDictionary(t => t.Id, t => t.Nom);
        var periodesFraisParId = periodesFrais.ToDictionary(p => p.Id, p => p.Libelle);
        var niveauxClassesParId = niveauxClasses.ToDictionary(n => n.Id, n => n.Nom);

        return grilles
            .Select(g => new GrilleTarifaireDto(
                g.Id, g.TypeFraisId, typesFraisParId.GetValueOrDefault(g.TypeFraisId, "?"),
                g.PeriodeFraisId, periodesFraisParId.GetValueOrDefault(g.PeriodeFraisId, "?"),
                g.Secteur, g.TypeEnseignement, g.Montant,
                g.NiveauClasseId, g.NiveauClasseId is { } id ? niveauxClassesParId.GetValueOrDefault(id, "?") : null))
            .ToList();
    }
}
