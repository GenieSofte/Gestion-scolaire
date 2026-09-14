namespace GenieSoft.Application.Common.Exceptions;

public sealed class NomUtilisateurDejaPrisException : Exception
{
    public NomUtilisateurDejaPrisException(string nomUtilisateur)
        : base($"Le nom d'utilisateur « {nomUtilisateur} » est déjà utilisé dans cet établissement.")
    {
    }
}
