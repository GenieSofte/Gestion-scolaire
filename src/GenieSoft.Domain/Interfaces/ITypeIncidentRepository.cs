using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ITypeIncidentRepository
{
    Task<TypeIncident?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TypeIncident>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(TypeIncident typeIncident);
}
