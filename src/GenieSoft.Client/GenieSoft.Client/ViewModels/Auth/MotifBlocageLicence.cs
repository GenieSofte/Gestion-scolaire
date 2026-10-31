using System;
using System.Net.Http;
using System.Threading.Tasks;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>Titre et message affichés par l'écran « poste bloqué » (AppareilBloqueView), selon la VRAIE cause du blocage.
///
/// Auparavant, tout échec de la vérification de licence — coupure de réseau, mais aussi erreur 500 du serveur, route absente,
/// session non reconnue — affichait le même « Reconnectez ce poste à internet » sous le titre « Poste non autorisé » : un utilisateur
/// parfaitement connecté, face à une erreur du serveur, cherchait une panne de réseau qui n'existait pas (RAPPORT.md §98).
///
/// Le message n'est JAMAIS tiré du texte de l'exception (technique, parfois une page d'hébergeur) : seul le code HTTP est repris,
/// parce que c'est l'information utile au support. Ce type ne décide pas QUI est bloqué (voir ConnexionViewModel, tolérance hors
/// ligne de 14 jours inchangée) : il dit seulement POURQUOI.</summary>
public sealed record MotifBlocageLicence(string Titre, string Message)
{
    /// <summary>Titre quand le serveur a répondu que ce poste est refusé : le seul cas où « non autorisé » est exact.</summary>
    public const string TitreRefus = "Poste non autorisé";

    /// <summary>Titre quand l'autorisation n'a pas pu être vérifiée : le poste n'est pas refusé, la vérification a échoué.</summary>
    public const string TitreVerificationImpossible = "Vérification du poste impossible";

    /// <summary>Message quand le serveur a répondu que ce poste est refusé.</summary>
    public const string MessageRefus = "Ce poste n'est pas autorisé à utiliser GenieSoft. Contactez le support.";

    /// <summary>Message quand le serveur n'a pas pu être joint. L'application ne sait pas qui est en cause : un serveur qui démarre coupe
    /// aussi la connexion, et accuser le poste faisait chercher une panne d'internet qui n'existait pas (signalé le 2026-10-31).</summary>
    public const string MessageReseau =
        "Impossible de joindre le serveur. Si ce poste a bien internet, le serveur est peut-être en train de démarrer : patientez une ou deux minutes, puis fermez et relancez GénieSchool. Sinon, vérifiez la connexion de ce poste.";

    /// <summary>Message quand le serveur met trop de temps à répondre (hébergeur gratuit qui se réveille, réseau très lent).</summary>
    public const string MessageServeurTropLent =
        "Le serveur met trop de temps à répondre. Patientez une minute, puis fermez et relancez GénieSchool ; si le problème persiste, contactez le support.";

    /// <summary>Message quand une erreur imprévue (lecture de la réponse, base locale…) a interrompu la vérification.</summary>
    public const string MessageErreurInattendue =
        "Une erreur inattendue a empêché de vérifier l'autorisation de ce poste. Fermez et relancez GénieSchool ; si le problème persiste, contactez le support.";

    /// <summary>Motif d'un refus explicite du serveur.</summary>
    public static MotifBlocageLicence Refuse() => new(TitreRefus, MessageRefus);

    /// <summary>Motif d'une vérification qui a échoué, déduit de l'exception levée par l'appel.</summary>
    public static MotifBlocageLicence Depuis(Exception exception) => exception switch
    {
        AppelApiEchoueException api => new(TitreVerificationImpossible, MessageServeur(api.CodeHttp)),
        TaskCanceledException => new(TitreVerificationImpossible, MessageServeurTropLent),
        HttpRequestException => new(TitreVerificationImpossible, MessageReseau),
        _ => new(TitreVerificationImpossible, MessageErreurInattendue),
    };

    /// <summary>Le serveur a répondu, mais par une erreur : le réseau n'est pas en cause, et le code aide le support.</summary>
    private static string MessageServeur(int? codeHttp)
    {
        var code = codeHttp is { } c ? $" (code {c})" : string.Empty;
        var aide = codeHttp is null ? "contactez le support" : "contactez le support en indiquant ce code";

        return codeHttp switch
        {
            // Pas de jeton valide : typiquement une connexion locale de repli (serveur injoignable au moment de se connecter).
            401 or 403 =>
                "Ce poste n'a pas pu confirmer votre connexion auprès du serveur. Patientez une ou deux minutes, vérifiez que le poste a bien internet, puis connectez-vous de nouveau à GénieSchool.",
            429 =>
                "Le serveur a reçu trop de demandes en peu de temps. Patientez un instant, puis fermez et relancez GénieSchool.",
            // Hébergeur qui redémarre ou se réveille.
            502 or 503 or 504 =>
                $"Le serveur est momentanément indisponible{code}. Patientez une ou deux minutes, puis fermez et relancez GénieSchool ; si le problème persiste, {aide}.",
            _ =>
                $"Le serveur n'a pas pu vérifier l'autorisation de ce poste{code}. Patientez quelques minutes, puis fermez et relancez GénieSchool ; si le problème persiste, {aide}.",
        };
    }
}
