using System.Linq;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Contrôle de droits côté POSTE (RAPPORT.md §93, S2) : jusqu'ici aucun service local ne
/// vérifiait la permission de l'utilisateur connecté — seul le serveur refusait, et seulement quand la
/// modification lui parvenait (HTTP ou synchro). Le garde ne s'applique que SI une session est ouverte :
/// l'application n'atteint jamais Paramètres sans connexion, et les services appelés hors session
/// (tests, amorçage) ne doivent pas être bloqués par un contrôle qui n'a alors aucun sens.</summary>
public static class GardeDroits
{
    /// <summary>Vrai si l'action est permise : soit aucune session n'est ouverte (voir le résumé de la classe),
    /// soit l'utilisateur connecté possède <paramref name="code"/>. Sert aussi à l'INTERFACE (lecture seule
    /// plutôt qu'un bouton qui échouerait).</summary>
    public static bool Autorise(string code) => !SessionUtilisateur.EstConnecte || SessionUtilisateur.APermission(code);

    /// <summary>Vrai si l'écran/la section est accessible : soit aucune session n'est ouverte,
    /// soit l'utilisateur connecté possède AU MOINS UNE des permissions données. Sert à la
    /// visibilité d'un écran/onglet entier (plusieurs permissions "Consulter" peuvent légitimer
    /// l'accès au même écran), contrairement à <see cref="Autorise"/> qui teste UN seul code pour
    /// UNE action précise.</summary>
    public static bool AutoriseUnDe(params string[] codes) =>
        !SessionUtilisateur.EstConnecte || codes.Any(SessionUtilisateur.APermission);

    /// <summary>Phrase de refus uniforme : « Vous n'avez pas le droit de créer une année scolaire. Demandez à un administrateur de le faire. »</summary>
    /// <summary>Finances, Travail 2 : refus du droit frais.parametrer, même texte partout.</summary>
    public const string RefusParametrageFrais = "Modifier les tarifs et les frais est réservé à la direction et à la comptabilité.";

    public static string MessageRefus(string action)
    {
        // Élision : « de créer », mais « d'archiver ».
        var de = action.Length > 0 && "aeiouyàâéèêëîïôûh".Contains(char.ToLowerInvariant(action[0])) ? "d'" : "de ";
        return $"Vous n'avez pas le droit {de}{action}. Demandez à un administrateur de le faire.";
    }

    /// <summary>Lève une <see cref="DomainException"/> (message destiné à l'utilisateur) si une
    /// session est ouverte et ne possède pas <paramref name="code"/>.</summary>
    public static void Exiger(string code, string messageRefus)
    {
        if (!Autorise(code))
        {
            throw new DomainException(messageRefus);
        }
    }
}
