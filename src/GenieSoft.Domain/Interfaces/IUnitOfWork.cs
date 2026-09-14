namespace GenieSoft.Domain.Interfaces;

public interface IUnitOfWork
{
    Task<int> EnregistrerAsync(CancellationToken ct);
}
