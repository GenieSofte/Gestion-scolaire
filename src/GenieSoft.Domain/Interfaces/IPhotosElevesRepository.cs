namespace GenieSoft.Domain.Interfaces;

/// <summary>Photos des élèves, côté serveur (RAPPORT.md §127.6, lot 5) : sert à revalider au push qu'un élève n'a qu'une photo active, même quand deux
/// postes hors ligne en ont pris une chacun.</summary>
public interface IPhotosElevesRepository
{
    /// <summary>Vrai si l'élève a une photo active autre que <paramref name="photoId"/>.</summary>
    Task<bool> ExisteAutreActiveAsync(Guid etablissementId, Guid eleveId, Guid photoId, CancellationToken ct);
}
