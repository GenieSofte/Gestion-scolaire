using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Infrastructure.Common;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime Maintenant => DateTime.UtcNow;
}
