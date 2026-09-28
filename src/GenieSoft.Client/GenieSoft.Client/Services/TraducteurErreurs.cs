using System;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>
/// Traduit une exception en message humain, orienté action, jamais une trace
/// technique brute — catalogue central posé pour les futurs écrans/retouches
/// (aucun écran existant n'est retouché par ce mécanisme, décision actée en
/// spec). AppelApiEchoueException/DomainException portent déjà un message
/// humain (serveur/domaine) : inchangé. Toute autre exception (ex.
/// DbUpdateException, erreur SQLite non prévue) tombe sur un message
/// générique plutôt que de laisser fuiter un détail technique jusqu'à l'UI.
/// </summary>
public static class TraducteurErreurs
{
    private const string MessageGenerique =
        "Une erreur inattendue est survenue. Vos données locales restent en sécurité — réessayez dans quelques instants.";

    public static string VersMessageHumain(Exception exception) => exception switch
    {
        AppelApiEchoueException => exception.Message,
        DomainException => exception.Message,
        _ => MessageGenerique,
    };
}
