using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Interfaces;

public interface IGrilleTarifaireRepository
{
    Task<GrilleTarifaire?> ObtenirParCombinaisonAsync(Guid etablissementId, Guid typeFraisId, Guid periodeFraisId, Secteur secteur, TypeEnseignement typeEnseignement, Guid? niveauClasseId, CancellationToken ct);
    Task<GrilleTarifaire?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<GrilleTarifaire>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(GrilleTarifaire grilleTarifaire);
}
