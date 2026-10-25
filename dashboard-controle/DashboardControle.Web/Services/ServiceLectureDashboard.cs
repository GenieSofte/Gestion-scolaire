using Npgsql;

namespace DashboardControle.Web.Services;

public sealed record EtablissementLecture(
    Guid EtablissementId,
    string Nom,
    bool Actif,
    int NombreActifs,
    int NombreTotal,
    bool EstSuspendu,
    string? MotifSuspension,
    DateTime? DateSuspension);

public sealed record AppareilLecture(
    Guid AppareilId,
    string NomAppareil,
    string TypeAppareil,
    DateTime? DerniereSync,
    string StatutLicence,
    DateTime? DateDebutAttente,
    bool EmpreinteSecondairePresente,
    string? StatutSecondaire);

public sealed record SynchronisationLecture(
    Guid AppareilId,
    DateTime DebutSync,
    DateTime? FinSync,
    string Statut,
    int? EnregistrementsPousses,
    int? EnregistrementsTires);

/// <summary>Administrateur d'un établissement, lu dans la vue dashboard_administrateurs (jamais la table utilisateur : ni hash, ni
/// tampon de sécurité, ni coordonnées).</summary>
public sealed record AdministrateurLecture(
    Guid UtilisateurId,
    string NomUtilisateur,
    string NomComplet,
    bool Actif,
    DateTime? DerniereConnexion,
    DateTime? ReinitialiseParSupportLe);

/// <summary>Ce dont la page de récupération assistée a besoin — une interface pour la tester sans base.</summary>
public interface ILectureAdministrateurs
{
    Task<IReadOnlyList<AdministrateurLecture>> ObtenirAdministrateursAsync(Guid etablissementId, CancellationToken ct);

    Task<AdministrateurLecture?> ObtenirAdministrateurAsync(Guid etablissementId, Guid utilisateurId, CancellationToken ct);

    Task<EtablissementLecture?> ObtenirEtablissementAsync(Guid etablissementId, CancellationToken ct);
}

/// <summary>Lit directement la base Postgres de production via le rôle restreint
/// dashboard_lecture (jamais l'API) — voir docs/superpowers/specs/
/// 2026-10-11-dashboard-controle-design.md. Connexion ouverte/fermée à chaque appel plutôt
/// que partagée : usage interne peu fréquent, pas de pool dédié nécessaire pour la V1.</summary>
public sealed class ServiceLectureDashboard : ILectureAdministrateurs
{
    private readonly string _chaineConnexion;

    public ServiceLectureDashboard(IConfiguration configuration)
    {
        var chaine = configuration["ConnexionLectureBaseDeDonnees"];
        _chaineConnexion = string.IsNullOrWhiteSpace(chaine)
            ? throw new InvalidOperationException("ConnexionLectureBaseDeDonnees manquant dans la configuration.")
            : chaine;
    }

    public async Task<IReadOnlyList<EtablissementLecture>> ObtenirEtablissementsAsync(CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(
            """
            SELECT e.etablissement_id, e.nom, e.actif,
                   COALESCE(n.nombre_actifs, 0), COALESCE(n.nombre_total, 0),
                   e.est_suspendu, e.motif_suspension, e.date_suspension
            FROM etablissement e
            LEFT JOIN dashboard_nombre_eleves n ON n.etablissement_id = e.etablissement_id
            WHERE NOT e.est_supprime
            ORDER BY e.nom
            """, connexion);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        var resultats = new List<EtablissementLecture>();
        while (await lecteur.ReadAsync(ct))
        {
            resultats.Add(new EtablissementLecture(
                lecteur.GetGuid(0), lecteur.GetString(1), lecteur.GetBoolean(2),
                lecteur.GetInt32(3), lecteur.GetInt32(4),
                lecteur.GetBoolean(5),
                lecteur.IsDBNull(6) ? null : lecteur.GetString(6),
                lecteur.IsDBNull(7) ? null : lecteur.GetDateTime(7)));
        }
        return resultats;
    }

    public async Task<EtablissementLecture?> ObtenirEtablissementAsync(Guid etablissementId, CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(
            "SELECT e.etablissement_id, e.nom, e.actif, " +
            "COALESCE(n.nombre_actifs, 0), COALESCE(n.nombre_total, 0), " +
            "e.est_suspendu, e.motif_suspension, e.date_suspension " +
            "FROM etablissement e " +
            "LEFT JOIN dashboard_nombre_eleves n ON n.etablissement_id = e.etablissement_id " +
            "WHERE e.etablissement_id = @id AND NOT e.est_supprime",
            connexion);
        commande.Parameters.AddWithValue("id", etablissementId);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        if (!await lecteur.ReadAsync(ct))
            return null;

        return new EtablissementLecture(
            lecteur.GetGuid(0), lecteur.GetString(1), lecteur.GetBoolean(2),
            lecteur.GetInt32(3), lecteur.GetInt32(4),
            lecteur.GetBoolean(5),
            lecteur.IsDBNull(6) ? null : lecteur.GetString(6),
            lecteur.IsDBNull(7) ? null : lecteur.GetDateTime(7));
    }

    public async Task<IReadOnlyList<AppareilLecture>> ObtenirAppareilsAsync(Guid etablissementId, CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(
            "SELECT appareil_id, nom_appareil, type_appareil, derniere_sync, statut_licence, date_debut_attente, " +
            "empreinte_secondaire IS NOT NULL, statut_secondaire " +
            "FROM appareil WHERE etablissement_id = @id AND NOT est_supprime ORDER BY nom_appareil",
            connexion);
        commande.Parameters.AddWithValue("id", etablissementId);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        var resultats = new List<AppareilLecture>();
        while (await lecteur.ReadAsync(ct))
        {
            resultats.Add(new AppareilLecture(
                lecteur.GetGuid(0), lecteur.GetString(1), lecteur.GetString(2),
                lecteur.IsDBNull(3) ? null : lecteur.GetDateTime(3),
                lecteur.GetString(4),
                lecteur.IsDBNull(5) ? null : lecteur.GetDateTime(5),
                lecteur.GetBoolean(6),
                lecteur.IsDBNull(7) ? null : lecteur.GetString(7)));
        }
        return resultats;
    }

    public async Task<IReadOnlyList<SynchronisationLecture>> ObtenirHistoriqueSyncAsync(Guid etablissementId, CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(
            """
            SELECT appareil_id, debut_sync, fin_sync, statut, enregistrements_pousses, enregistrements_tires
            FROM journal_synchronisation
            WHERE etablissement_id = @id AND NOT est_supprime
            ORDER BY debut_sync DESC
            LIMIT 50
            """, connexion);
        commande.Parameters.AddWithValue("id", etablissementId);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        var resultats = new List<SynchronisationLecture>();
        while (await lecteur.ReadAsync(ct))
        {
            resultats.Add(new SynchronisationLecture(
                lecteur.GetGuid(0), lecteur.GetDateTime(1),
                lecteur.IsDBNull(2) ? null : lecteur.GetDateTime(2),
                lecteur.GetString(3),
                lecteur.IsDBNull(4) ? null : lecteur.GetInt32(4),
                lecteur.IsDBNull(5) ? null : lecteur.GetInt32(5)));
        }
        return resultats;
    }

    private const string RequeteAdministrateurs =
        "SELECT utilisateur_id, nom_utilisateur, nom_complet, actif, derniere_connexion, reinitialise_par_support_le " +
        "FROM dashboard_administrateurs WHERE etablissement_id = @id";

    public async Task<IReadOnlyList<AdministrateurLecture>> ObtenirAdministrateursAsync(Guid etablissementId, CancellationToken ct) =>
        await LireAdministrateursAsync(RequeteAdministrateurs + " ORDER BY nom_complet", etablissementId, null, ct);

    public async Task<AdministrateurLecture?> ObtenirAdministrateurAsync(Guid etablissementId, Guid utilisateurId, CancellationToken ct) =>
        (await LireAdministrateursAsync(RequeteAdministrateurs + " AND utilisateur_id = @utilisateur", etablissementId, utilisateurId, ct))
            .SingleOrDefault();

    private async Task<IReadOnlyList<AdministrateurLecture>> LireAdministrateursAsync(string requete, Guid etablissementId, Guid? utilisateurId, CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(requete, connexion);
        commande.Parameters.AddWithValue("id", etablissementId);
        if (utilisateurId is not null) commande.Parameters.AddWithValue("utilisateur", utilisateurId.Value);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        var resultats = new List<AdministrateurLecture>();
        while (await lecteur.ReadAsync(ct))
        {
            resultats.Add(new AdministrateurLecture(
                lecteur.GetGuid(0), lecteur.GetString(1), lecteur.GetString(2), lecteur.GetBoolean(3),
                lecteur.IsDBNull(4) ? null : lecteur.GetDateTime(4),
                lecteur.IsDBNull(5) ? null : lecteur.GetDateTime(5)));
        }
        return resultats;
    }
}
