using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Interfaces;

public interface IEtablissementTypeEnseignementActifRepository
{
    Task<EtablissementTypeEnseignementActif?> ObtenirParTypeAsync(Guid etablissementId, TypeEnseignement typeEnseignement, CancellationToken ct);
    Task<IReadOnlyList<EtablissementTypeEnseignementActif>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(EtablissementTypeEnseignementActif etablissementTypeEnseignementActif);
}
