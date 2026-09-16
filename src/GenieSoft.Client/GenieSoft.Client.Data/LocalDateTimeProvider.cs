using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Client.Data;

public sealed class LocalDateTimeProvider : IDateTimeProvider
{
    public DateTime Maintenant => DateTime.UtcNow;
}
