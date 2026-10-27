using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Interfaces;

/// <summary>Signature et cachet de l'établissement, côté serveur (RAPPORT.md §127.5, lot 4) : sert à revalider au push qu'il n'y a qu'une image active de
/// chaque type, même quand deux postes hors ligne en ont déposé une chacun.</summary>
public interface IVisuelsOfficielsRepository
{
    /// <summary>Vrai si l'établissement a, pour ce type, une image active autre que <paramref name="visuelId"/>.</summary>
    Task<bool> ExisteAutreActifAsync(Guid etablissementId, TypeVisuelOfficiel type, Guid visuelId, CancellationToken ct);
}
