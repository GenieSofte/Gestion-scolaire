using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IEtablissementRepository
{
    Task<Etablissement?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    void Ajouter(Etablissement etablissement);
}
