namespace GenieSoft.Application.Common.Exceptions;

public sealed class MotDePasseActuelIncorrectException : Exception
{
    public MotDePasseActuelIncorrectException() : base("Le mot de passe actuel est incorrect.")
    {
    }
}
