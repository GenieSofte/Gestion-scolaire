namespace GenieSoft.Application.Common.Interfaces;

/// <summary>Exécute une action pendant qu'aucune autre requête ne tient le verrou du même élève (Finances, Travail 1b) : deux
/// remboursements simultanés ne dépassent jamais le crédit. Le verrou dure le temps d'une transaction de la base.</summary>
public interface IVerrouEleve
{
    Task<T> ExecuterAsync<T>(Guid eleveId, Func<Task<T>> action, CancellationToken ct);
}
