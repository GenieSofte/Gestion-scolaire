namespace GenieSoft.Application.Common.Exceptions;

public sealed class TypeEnseignementDejaActifException : Exception
{
    public TypeEnseignementDejaActifException(string motif)
        : base(motif)
    {
    }
}
