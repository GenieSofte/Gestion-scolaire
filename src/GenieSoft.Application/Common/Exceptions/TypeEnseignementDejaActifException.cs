namespace GenieSoft.Application.Common.Exceptions;

public sealed class TypeEnseignementDejaActifException : Exception
{
    public TypeEnseignementDejaActifException(string typeEnseignement)
        : base($"Le type d'enseignement « {typeEnseignement} » est déjà activé pour cet établissement.")
    {
    }
}
