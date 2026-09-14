namespace GenieSoft.Application.Common.Exceptions;

public sealed class RessourceReferenceeIntrouvableException : Exception
{
    public RessourceReferenceeIntrouvableException(string typeRessource)
        : base($"La ressource référencée ({typeRessource}) est introuvable ou n'appartient pas à cet établissement.")
    {
    }
}
