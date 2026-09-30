namespace GenieSoft.Application.Common.Exceptions;

public sealed class InscriptionDejaExistanteException : Exception
{
    public InscriptionDejaExistanteException()
        : base("Cet élève a déjà une inscription pour cette année scolaire.")
    {
    }
}
