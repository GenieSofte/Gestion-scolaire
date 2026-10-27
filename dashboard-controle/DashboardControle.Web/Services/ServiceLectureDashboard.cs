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
    DateTime? DateSuspension,
    string? CodeRattachement = null)
{
    /// <summary>« K7PM-4XQ2 », tel qu'on le dicte à qui installe les postes (même présentation que ReglesCodeRattachement côté GénieSoft).</summary>
    public string? CodeRattachementAffiche => CodeRattachement is { Length: 8 } code ? $"{code[..4]}-{code[4..]}" : CodeRattachement;
}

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

/// <summary>Fiche d'un pays du référentiel (RAPPORT.md §127.10) et nombre d'établissements qui en gardent une copie.</summary>
public sealed record PaysLecture(
    string Code,
    string Nom,
    string IntituleEtat,
    string? DeviseNationale,
    string? CouleursDrapeau,
    string MinistereEducation,
    string? MinistereEnseignementProfessionnel,
    string? LibelleDirectionRegionale,
    IReadOnlyList<string> Regions,
    string Devise,
    string LangueOfficielle,
    string? OrganismeExamens,
    int NombreEtablissements)
{
    private static readonly System.Text.RegularExpressions.Regex FormatCouleur = new("^#[0-9A-Fa-f]{6}$");

    /// <summary>Couleurs du drapeau, dans l'ordre (« #RRGGBB »). Toute autre valeur est écartée : ces couleurs sont injectées
    /// dans un attribut style, et l'API n'est pas la seule à pouvoir écrire en base.</summary>
    public IReadOnlyList<string> Couleurs =>
        string.IsNullOrWhiteSpace(CouleursDrapeau)
            ? []
            : CouleursDrapeau.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(c => FormatCouleur.IsMatch(c))
                .ToList();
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
            "e.est_suspendu, e.motif_suspension, e.date_suspension, c.code " +
            "FROM etablissement e " +
            "LEFT JOIN dashboard_nombre_eleves n ON n.etablissement_id = e.etablissement_id " +
            "LEFT JOIN code_rattachement_etablissement c ON c.etablissement_id = e.etablissement_id " +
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
            lecteur.IsDBNull(7) ? null : lecteur.GetDateTime(7),
            lecteur.IsDBNull(8) ? null : lecteur.GetString(8));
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

    private const string RequetePays =
        """
        SELECT p.code, p.nom, p.intitule_etat, p.devise_nationale, p.couleurs_drapeau, p.ministere_education,
               p.ministere_enseignement_professionnel, p.libelle_direction_regionale, p.regions, p.devise,
               p.langue_officielle, p.organisme_examens,
               (SELECT COUNT(*) FROM etablissement e WHERE e.pays_id = p.pays_id AND NOT e.est_supprime)::int
        FROM pays p
        """;

    /// <summary>Tout le référentiel des pays, trié par nom.</summary>
    public async Task<IReadOnlyList<PaysLecture>> ObtenirPaysAsync(CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(RequetePays + " ORDER BY p.nom", connexion);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        var resultats = new List<PaysLecture>();
        while (await lecteur.ReadAsync(ct))
            resultats.Add(LirePays(lecteur));
        return resultats;
    }

    /// <summary>La fiche du pays <paramref name="code"/> (code ISO, sans tenir compte de la casse), ou null.</summary>
    public async Task<PaysLecture?> ObtenirPaysParCodeAsync(string code, CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(RequetePays + " WHERE p.code = @code", connexion);
        commande.Parameters.AddWithValue("code", (code ?? string.Empty).Trim().ToUpperInvariant());
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        return await lecteur.ReadAsync(ct) ? LirePays(lecteur) : null;
    }

    private static PaysLecture LirePays(NpgsqlDataReader lecteur)
    {
        string? Texte(int i) => lecteur.IsDBNull(i) ? null : lecteur.GetString(i);
        var regions = Texte(8);

        return new PaysLecture(
            lecteur.GetString(0), lecteur.GetString(1), lecteur.GetString(2), Texte(3), Texte(4), lecteur.GetString(5),
            Texte(6), Texte(7),
            string.IsNullOrWhiteSpace(regions) ? [] : regions.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            lecteur.GetString(9), lecteur.GetString(10), Texte(11), lecteur.GetInt32(12));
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
