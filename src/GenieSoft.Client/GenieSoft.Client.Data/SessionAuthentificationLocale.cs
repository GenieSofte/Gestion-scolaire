namespace GenieSoft.Client.Data;

/// <summary>
/// Cache local du dernier JWT obtenu par une connexion en ligne réussie —
/// une seule ligne par poste, remplacée à chaque nouvelle connexion en
/// ligne. N'hérite PAS d'EntiteBase : structure purement locale à ce poste,
/// jamais elle-même synchronisée (même raison d'être que ChangementSortant).
/// Permet à ServiceSynchronisationArrierePlan de continuer à synchroniser
/// après une perte de réseau, et sert de repère de validité pour un repli
/// vers ServiceAuthLocale (voir ConnexionViewModel).
/// </summary>
public sealed class SessionAuthentificationLocale
{
    public Guid Id { get; private set; }
    public string Jeton { get; private set; } = null!;
    public DateTime DateExpiration { get; private set; }
    public Guid EtablissementId { get; private set; }
    public Guid UtilisateurId { get; private set; }

    private SessionAuthentificationLocale()
    {
    }

    public SessionAuthentificationLocale(string jeton, DateTime dateExpiration, Guid etablissementId, Guid utilisateurId)
    {
        Id = Guid.NewGuid();
        Jeton = jeton;
        DateExpiration = dateExpiration;
        EtablissementId = etablissementId;
        UtilisateurId = utilisateurId;
    }
}
