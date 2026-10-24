namespace GenieSoft.Application.Common.Exceptions;

/// <summary>Un mot de passe redemandé à un utilisateur DÉJÀ connecté (changement du sien, confirmation d'une action sensible) est faux.
/// Volontairement distinct d'IdentifiantsInvalidesException : ce n'est pas un échec d'authentification de la requête, la session reste
/// valable — l'Api répond donc 400 et non 401, que le poste traduirait par « session expirée ».</summary>
public sealed class MotDePasseActuelIncorrectException : Exception
{
    public MotDePasseActuelIncorrectException(string message = "Le mot de passe actuel est incorrect.") : base(message)
    {
    }
}
