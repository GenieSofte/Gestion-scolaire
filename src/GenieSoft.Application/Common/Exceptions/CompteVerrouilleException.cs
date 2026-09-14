namespace GenieSoft.Application.Common.Exceptions;

public sealed class CompteVerrouilleException : Exception
{
    public DateTime VerrouilleJusquA { get; }

    public CompteVerrouilleException(DateTime verrouilleJusquA)
        : base("Compte temporairement verrouillé après plusieurs échecs de connexion.")
    {
        VerrouilleJusquA = verrouilleJusquA;
    }
}
