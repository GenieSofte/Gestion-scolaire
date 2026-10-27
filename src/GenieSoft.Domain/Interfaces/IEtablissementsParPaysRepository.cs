using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

/// <summary>Établissements rattachés à un pays : sert à reporter une modification de la fiche du pays sur la copie que chaque
/// établissement en garde (RAPPORT.md §127.10). Côté serveur seulement — un poste ne connaît que son propre établissement.</summary>
public interface IEtablissementsParPaysRepository
{
    Task<IReadOnlyList<Etablissement>> ObtenirParPaysAsync(Guid paysId, CancellationToken ct);
}
