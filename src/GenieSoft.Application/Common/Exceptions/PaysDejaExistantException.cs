namespace GenieSoft.Application.Common.Exceptions;

public sealed class PaysDejaExistantException : Exception
{
    public PaysDejaExistantException(string code)
        : base($"Le pays de code « {code} » existe déjà dans le référentiel : modifiez sa fiche au lieu d'en créer une nouvelle.")
    {
    }
}
