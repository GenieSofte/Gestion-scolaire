namespace GenieSoft.Domain.Interfaces;

public interface IUnitOfWork
{
    Task<int> EnregistrerAsync(CancellationToken ct);

    /// <summary>Abandonne les modifications non enregistrées (isolation par élément au push).</summary>
    void AbandonnerChangements();
}
