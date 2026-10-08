using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.GrillesTarifaires.Queries.ResoudreMontantGrilleTarifaire;

public sealed class ResoudreMontantGrilleTarifaireHandler : IRequestHandler<ResoudreMontantGrilleTarifaireQuery, decimal?>
{
    private readonly IGrilleTarifaireRepository _grillesTarifaires;
    private readonly IClasseRepository _classes;
    private readonly IEtablissementRepository _etablissements;

    public ResoudreMontantGrilleTarifaireHandler(IGrilleTarifaireRepository grillesTarifaires, IClasseRepository classes, IEtablissementRepository etablissements)
    {
        _grillesTarifaires = grillesTarifaires;
        _classes = classes;
        _etablissements = etablissements;
    }

    /// <summary>Priorité à la grille spécifique au niveau de la classe de l'élève, repli sur
    /// la grille générique (niveau=null) de la même combinaison secteur × type
    /// d'enseignement si aucune n'est configurée pour ce niveau précis.</summary>
    public async Task<decimal?> Handle(ResoudreMontantGrilleTarifaireQuery request, CancellationToken ct)
    {
        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null) return null;

        var etablissement = await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct);
        if (etablissement is null) return null;

        var specifique = await _grillesTarifaires.ObtenirParCombinaisonAsync(
            request.EtablissementId, request.TypeFraisId, request.PeriodeFraisId, etablissement.Secteur, classe.TypeEnseignement, classe.NiveauClasseId, ct);
        if (specifique is not null) return specifique.Montant;

        var generique = await _grillesTarifaires.ObtenirParCombinaisonAsync(
            request.EtablissementId, request.TypeFraisId, request.PeriodeFraisId, etablissement.Secteur, classe.TypeEnseignement, null, ct);
        return generique?.Montant;
    }
}
