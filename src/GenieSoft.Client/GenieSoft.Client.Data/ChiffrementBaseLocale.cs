using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;

namespace GenieSoft.Client.Data;

/// <summary>
/// Chiffrement au repos de la base locale SQLite (RAPPORT.md §28,
/// recommandation §10.1 : « un poste volé, un ordinateur oublié... n'importe
/// qui avec ce fichier .db en lecture accède en clair à tous les élèves »).
/// Le moteur natif SQLCipher (<c>SQLitePCLRaw.bundle_e_sqlcipher</c>, voir
/// <c>App.axaml.cs</c> pour l'initialisation) chiffre le fichier dès qu'une
/// connexion fournit un mot de passe — sans mot de passe, il se comporte
/// exactement comme SQLite standard (c'est pourquoi les ~46 sites de test
/// qui appellent <see cref="GenieSoftLocalDbContext.CreerOptions"/> sans mot
/// de passe continuent de fonctionner en clair, sans aucun changement : ce
/// sont des bases éphémères de test, jamais de données réelles).
///
/// Cette classe répond à deux questions distinctes :
/// 1. Quelle est la clé de chiffrement de ce poste, et où vit-elle ? Jamais
///    à côté du fichier qu'elle protège (recommandation explicite du
///    §10.1) — protégée au repos par <c>Microsoft.AspNetCore.DataProtection</c>
///    dans un fichier séparé.
/// 2. Que faire d'une base locale déjà créée avant ce chantier, donc encore
///    en clair ? La migrer en place vers un fichier chiffré via le mécanisme
///    d'export natif de SQLCipher (<c>sqlcipher_export</c>), sans perte de
///    données et sans jamais supprimer l'original avant que la copie
///    chiffrée soit confirmée complète.
/// </summary>
public static class ChiffrementBaseLocale
{
    private const string NomFichierCle = "cle-base-locale.dat";
    private const string NomDossierProtection = "cles-protection";
    private const string ObjectifProtection = "GenieSoft.Client.Data.ChiffrementBaseLocale.v1";

    /// <summary>Sérialise <see cref="ObtenirOuCreerCle"/> et
    /// <see cref="MigrerVersChiffreSiNecessaire"/> : toutes deux appelées depuis
    /// GenieSoftLocalDbContext.OuvrirBaseParDefaut(), elle-même invoquée
    /// indépendamment par une trentaine de Service*Local différents, chacun
    /// ouvrant son propre contexte — sans ce verrou, plusieurs appels
    /// concurrents au tout premier démarrage pourraient (a) migrer le même
    /// fichier en même temps (constaté en production le 2026-09-30 : process
    /// en état D, fichiers .chiffrement-tmp/-journal orphelins) ou (b) générer
    /// chacun sa propre clé aléatoire en parallèle avant qu'aucune n'existe
    /// encore sur disque (check-then-write non protégé sur cheminCle),
    /// laissant un appelant migrer/ouvrir avec une clé différente de celle
    /// écrite en dernier par un autre thread. Un verrou process-wide suffit
    /// (un seul fichier de base locale par poste) ; après le premier appel
    /// réussi de chaque méthode, les suivants ressortent immédiatement sans
    /// rien faire (clé déjà écrite, EstEnClair devient faux).</summary>
    private static readonly object VerrouChiffrement = new();

    /// <summary>Lit la clé de chiffrement de ce poste, ou en génère une
    /// nouvelle (256 bits aléatoires) au premier appel. La clé elle-même
    /// n'est jamais écrite en clair sur disque : seule sa forme protégée par
    /// Data Protection l'est, dans <see cref="NomDossierProtection"/> (trousseau
    /// de clés de protection) + <see cref="NomFichierCle"/> (secret protégé).
    /// Aucune dépendance à un stockage sécurisé natif de l'OS pour l'instant
    /// (DPAPI Windows/Keychain macOS/Secret Service Linux) : Data Protection
    /// est la seule option testable sur les 3 OS desktop depuis cet
    /// environnement de développement (Linux) — voir RAPPORT.md §28 pour la
    /// portée exacte de cette décision. Depuis 2026-10-28, sous Windows, le
    /// trousseau est scellé par DPAPI (<see cref="TrousseauClesPoste"/>).</summary>
    public static string ObtenirOuCreerCle(string dossierDonnees) => ObtenirOuCreerCle(dossierDonnees, TrousseauClesPoste.Actuel);

    /// <summary>Réservé aux tests : le trousseau choisi plutôt que celui du
    /// système. Un poste dont la clé est encore dans le trousseau en clair la
    /// voit passer dans le trousseau scellé ; l'ancien n'est supprimé qu'une
    /// fois la nouvelle forme écrite, jamais avant (sinon la base serait
    /// perdue).</summary>
    public static string ObtenirOuCreerCle(string dossierDonnees, TrousseauClesPoste trousseau)
    {
        lock (VerrouChiffrement)
        {
            var protecteur = trousseau.Protecteur(Path.Combine(dossierDonnees, trousseau.Nommer(NomDossierProtection)), ObjectifProtection);

            var cheminCle = Path.Combine(dossierDonnees, trousseau.Nommer(NomFichierCle));
            if (File.Exists(cheminCle))
            {
                var cle = protecteur.Unprotect(File.ReadAllText(cheminCle));
                SupprimerTrousseauEnClair(dossierDonnees, trousseau);
                return cle;
            }

            var cleBrute = (trousseau.EstScelle ? LireCleDuTrousseauEnClair(dossierDonnees) : null)
                ?? Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            var cheminTemporaire = cheminCle + ".tmp";
            File.WriteAllText(cheminTemporaire, protecteur.Protect(cleBrute));
            File.Move(cheminTemporaire, cheminCle, overwrite: true);
            SupprimerTrousseauEnClair(dossierDonnees, trousseau);
            return cleBrute;
        }
    }

    /// <summary>AUDIT W3 : une base chiffrée dont la clé a disparu (mot de passe Windows réinitialisé, profil recréé) est illisible pour
    /// toujours. Avant qu'une nouvelle clé ne soit générée, elle est renommée (avec ses fichiers -wal et -shm) au lieu d'être rouverte
    /// en vain : le poste repart d'une base vide et se resynchronise. Rend le nouveau chemin, ou null s'il n'y avait rien à faire.</summary>
    public static string? MettreDeCoteBaseSansCle(string dossierDonnees, string cheminBase) =>
        MettreDeCoteBaseSansCle(dossierDonnees, cheminBase, TrousseauClesPoste.Actuel, DateTime.UtcNow);

    public static string? MettreDeCoteBaseSansCle(string dossierDonnees, string cheminBase, TrousseauClesPoste trousseau, DateTime maintenant)
    {
        lock (VerrouChiffrement)
        {
            var cleConnue = File.Exists(Path.Combine(dossierDonnees, trousseau.Nommer(NomFichierCle)))
                || (trousseau.EstScelle && File.Exists(Path.Combine(dossierDonnees, NomFichierCle)));
            if (cleConnue || !File.Exists(cheminBase) || EstEnClair(cheminBase)) return null;

            var miseDeCote = $"{cheminBase}.illisible-{maintenant:yyyyMMddHHmmss}";
            File.Move(cheminBase, miseDeCote);
            foreach (var suffixe in new[] { "-wal", "-shm" })
            {
                if (File.Exists(cheminBase + suffixe)) File.Move(cheminBase + suffixe, miseDeCote + suffixe);
            }

            return miseDeCote;
        }
    }

    private static string? LireCleDuTrousseauEnClair(string dossierDonnees)
    {
        var cheminCle = Path.Combine(dossierDonnees, NomFichierCle);
        if (!File.Exists(cheminCle)) return null;
        var protecteur = TrousseauClesPoste.SansProtection.Protecteur(Path.Combine(dossierDonnees, NomDossierProtection), ObjectifProtection);
        return protecteur.Unprotect(File.ReadAllText(cheminCle));
    }

    private static void SupprimerTrousseauEnClair(string dossierDonnees, TrousseauClesPoste trousseau)
    {
        trousseau.SupprimerAncien(dossierDonnees, NomFichierCle);
        trousseau.SupprimerAncien(dossierDonnees, NomDossierProtection);
    }

    /// <summary>Migre en place un fichier de base locale existant, encore en
    /// clair (créé par une version antérieure à ce chantier), vers un
    /// fichier chiffré avec <paramref name="cle"/>. Ne fait rien si le
    /// fichier n'existe pas encore (première ouverture : sera créé
    /// directement chiffré) ou s'il l'est déjà. Jamais destructif avant
    /// confirmation : la copie chiffrée est écrite dans un fichier
    /// temporaire, et ne remplace l'original qu'une fois l'export terminé
    /// avec succès.</summary>
    public static void MigrerVersChiffreSiNecessaire(string cheminFichier, string cle)
    {
        lock (VerrouChiffrement)
        {
            MigrerVersChiffreSiNecessaireSansVerrou(cheminFichier, cle);
        }
    }

    private static void MigrerVersChiffreSiNecessaireSansVerrou(string cheminFichier, string cle)
    {
        if (!File.Exists(cheminFichier) || !EstEnClair(cheminFichier)) return;

        var cheminTemp = cheminFichier + ".chiffrement-tmp";
        // Nettoie aussi le journal d'une tentative précédente interrompue (ex.
        // processus tué en plein milieu d'une migration bloquée) — sans ça, un
        // fichier ".chiffrement-tmp-journal" orphelin peut subsister à côté
        // d'un nouveau ".chiffrement-tmp" fraîchement créé, un état que SQLite
        // n'a aucune raison de gérer correctement.
        File.Delete(cheminTemp);
        File.Delete(cheminTemp + "-journal");

        // Le contexte EF Core qui vient de créer/écrire cheminFichier (en
        // clair) est déjà disposé côté appelant, mais Microsoft.Data.Sqlite
        // garde sa connexion native au pool (Dispose() ne ferme pas
        // vraiment le descripteur, pour réutilisation) — cette connexion
        // pooled retient un verrou WAL qui fait échouer PRAGMA
        // journal_mode=DELETE ci-dessous avec "database is locked".
        // ClearAllPools() force la fermeture réelle de toute connexion
        // pooled avant d'ouvrir la nôtre.
        SqliteConnection.ClearAllPools();

        using (var source = new SqliteConnection($"Data Source={cheminFichier}"))
        {
            source.Open();
            // EF Core active PRAGMA journal_mode=WAL par défaut sur toute
            // base SQLite qu'il ouvre — le fichier en clair migré ici en
            // porte donc les annexes {cheminFichier}-wal/-shm. Basculer en
            // DELETE checkpointe et supprime ces deux fichiers : sans cette
            // étape, ils survivent au File.Replace ci-dessous (qui ne
            // renomme que le fichier .db lui-même) et la réouverture du
            // fichier chiffré échoue avec "file is not a database", SQLite
            // tentant de réconcilier un WAL désormais orphelin avec un
            // fichier principal totalement différent (diagnostiqué en
            // isolant : le fichier temporaire chiffré s'ouvrait très bien
            // avant renommage, seul le chemin final échouait après).
            ExecuterNonQuery(source, "PRAGMA journal_mode=DELETE");
            ExecuterNonQuery(source, $"ATTACH DATABASE '{EchapperLitteralSql(cheminTemp)}' AS chiffree KEY '{EchapperLitteralSql(cle)}'");
            // Sans ceci, sqlcipher_export fsync each après chaque table créée sur
            // la base attachée (synchronous=FULL par défaut) — avec les ~70 tables
            // du schéma, mesuré à 54 secondes en pratique (2026-09-30, cause réelle
            // du gel signalé en production) contre <1 seconde avec ce PRAGMA. Sûr
            // ici : cheminTemp est un fichier jetable tant que File.Replace
            // ci-dessous n'a pas eu lieu — une coupure de courant pendant l'export
            // ne corromprait qu'un fichier temporaire déjà destiné à être
            // retenté, jamais cheminFichier (l'original, jamais touché avant le
            // remplacement final confirmé).
            ExecuterNonQuery(source, "PRAGMA chiffree.synchronous=OFF");
            ExecuterNonQuery(source, "SELECT sqlcipher_export('chiffree')");
            ExecuterNonQuery(source, "DETACH DATABASE chiffree");
        }

        if (!File.Exists(cheminTemp) || new FileInfo(cheminTemp).Length == 0)
        {
            throw new InvalidOperationException(
                $"La migration vers un fichier chiffré a échoué silencieusement pour '{cheminFichier}' : " +
                $"'{cheminTemp}' n'a pas été produit. Fichier original laissé intact, aucune donnée perdue.");
        }

        File.Replace(cheminTemp, cheminFichier, destinationBackupFileName: null);
    }

    private static void ExecuterNonQuery(SqliteConnection connexion, string sql)
    {
        using var commande = connexion.CreateCommand();
        commande.CommandText = sql;
        commande.ExecuteNonQuery();
    }

    /// <summary>Un fichier SQLite non chiffré commence toujours par la chaîne
    /// magique "SQLite format 3\0" (16 octets) — un fichier chiffré par
    /// SQLCipher est indiscernable de données aléatoires dès le premier
    /// octet. Un fichier trop court pour porter cet en-tête (vide ou
    /// tronqué) est traité comme "pas en clair" : rien à migrer, laissé tel
    /// quel pour que l'ouverture normale échoue avec une erreur explicite
    /// plutôt que cette fonction n'invente un comportement.</summary>
    private static bool EstEnClair(string cheminFichier)
    {
        using var flux = File.OpenRead(cheminFichier);
        if (flux.Length < 16) return false;

        Span<byte> entete = stackalloc byte[16];
        flux.ReadExactly(entete);
        return System.Text.Encoding.ASCII.GetString(entete) == "SQLite format 3\0";
    }

    /// <summary>Échappe un littéral SQL entre apostrophes (double les
    /// apostrophes internes) — <c>ATTACH DATABASE</c> n'accepte pas de
    /// paramètres liés pour le chemin/la clé, contrairement à une requête
    /// normale. Le chemin vient de <see cref="DossierDonneesLocal"/> (jamais
    /// saisi par l'utilisateur) et la clé est générée par
    /// <see cref="ObtenirOuCreerCle"/> (alphabet Base64, sans apostrophe) :
    /// aucune des deux ne devrait jamais contenir d'apostrophe en pratique,
    /// cet échappement est une défense en profondeur, pas une réponse à un
    /// cas réel observé.</summary>
    private static string EchapperLitteralSql(string valeur) => valeur.Replace("'", "''");
}
