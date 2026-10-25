namespace GenieSoft.Domain.Regles;

/// <summary>Verrouillage après échecs de connexion et message d'échec, partagés par le serveur et la connexion hors-ligne du poste.
/// Le message est le MÊME pour un identifiant inconnu, un mauvais mot de passe et un compte verrouillé (sans quoi on saurait quels
/// comptes existent, ou qu'un mot de passe tapé pendant le verrouillage était le bon) — d'où la mention du blocage, pour qu'un
/// utilisateur légitimement bloqué comprenne quand même ce qui lui arrive.</summary>
public static class PolitiqueConnexion
{
    public const int SeuilTentatives = 5;

    public static readonly TimeSpan DureeVerrouillage = TimeSpan.FromMinutes(15);

    /// <summary>Un mot de passe temporaire (création d'un compte, réinitialisation par un administrateur) circule de la main à la main :
    /// passé ce délai sans avoir été remplacé, il ne permet plus de se connecter.</summary>
    public static readonly TimeSpan DureeValiditeMotDePasseTemporaire = TimeSpan.FromHours(72);

    /// <summary>Plus court quand c'est le support GénieSchool qui l'a dicté au téléphone : il n'a qu'à servir à la connexion qui suit.</summary>
    public static readonly TimeSpan DureeValiditeMotDePasseSupport = TimeSpan.FromHours(24);

    public const string MessageMotDePasseTemporaireExpire =
        "Votre mot de passe temporaire a expiré. Demandez-en un nouveau à l'administrateur de votre établissement.";

    /// <summary>Même principe que <see cref="MessageIdentifiantsInvalides"/> : identifiant inconnu, code faux ou déjà utilisé, compte bloqué
    /// ou sans code donnent la même réponse.</summary>
    public static readonly string MessageCodeSecoursInvalide =
        $"Identifiant ou code de secours incorrect. Un code ne sert qu'une fois. Après {SeuilTentatives} essais manqués, le compte est bloqué {DureeVerrouillage.TotalMinutes:0} minutes.";

    public static readonly string MessageIdentifiantsInvalides =
        $"Identifiant ou mot de passe incorrect. Après {SeuilTentatives} essais manqués, le compte est bloqué {DureeVerrouillage.TotalMinutes:0} minutes.";
}
