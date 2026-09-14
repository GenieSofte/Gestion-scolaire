using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IIncidentDisciplinaireRepository
{
    Task<IncidentDisciplinaire?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<IncidentDisciplinaire>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(IncidentDisciplinaire incidentDisciplinaire);
}
