using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IEleveRepository
{
    Task<Eleve?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Eleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Eleve eleve);

    /// <summary>« Prénom Nom » de l'élève de l'établissement qui porte déjà ce matricule (casse et espaces ignorés), autre que
    /// <paramref name="ignorerId"/> ; null s'il est libre (RAPPORT.md §221).</summary>
    Task<string?> PorteurMatriculeAsync(Guid etablissementId, string matricule, Guid ignorerId, CancellationToken ct);
}
