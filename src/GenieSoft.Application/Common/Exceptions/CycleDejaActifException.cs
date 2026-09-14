namespace GenieSoft.Application.Common.Exceptions;

public sealed class CycleDejaActifException : Exception
{
    public CycleDejaActifException(string cycle)
        : base($"Le cycle « {cycle} » est déjà activé pour cet établissement.")
    {
    }
}
