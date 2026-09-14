namespace GenieSoft.Application.Common.Exceptions;

public sealed class CompteDesactiveException : Exception
{
    public CompteDesactiveException() : base("Ce compte a été désactivé.")
    {
    }
}
