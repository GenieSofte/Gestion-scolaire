namespace GenieSoft.Client.Data;

/// <summary>Lecture des éléments de l'Outbox local (<see cref="ChangementSortant"/>)
/// — <c>ChangementSortant</c> n'est pas une entité Domain (elle vit dans
/// <c>GenieSoft.Client.Data</c>, jamais synchronisée elle-même), donc cette
/// interface vit ici plutôt que dans <c>GenieSoft.Domain.Interfaces</c> comme
/// le reste des repositories Local qui, eux, miroitent un repository serveur.</summary>
public interface IChangementSortantRepository
{
    /// <summary>Les changements passés en quarantaine (rejetés
    /// <c>maxTentatives</c> fois par le serveur, plus renvoyés
    /// automatiquement) — voir <see cref="ChangementSortant.EnregistrerRejet"/>.
    /// Triés du plus récent au plus ancien.</summary>
    Task<IReadOnlyList<ChangementSortant>> ObtenirEnQuarantaineAsync(CancellationToken ct);
}
