using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Regles;

/// <summary>
/// Ce qu'un compte du rôle Enseignant peut voir et faire (RAPPORT.md §142-143). Calculé, jamais saisi : à partir des affectations de
/// l'enseignant, les couples (classe, matière) qu'il enseigne et les classes dont il est titulaire. La même règle sert au poste (filtrage des
/// lectures, contrôle des écritures) et au serveur (revérification du push).
/// </summary>
public sealed class PerimetreEnseignant
{
    /// <summary>Code du rôle système des enseignants (RoleConfiguration).</summary>
    public const string CodeRole = "ENSEIGNANT";

    /// <summary>Permissions du rôle Enseignant qui ne lui reviennent pas (RAPPORT.md §142, E4) : retirées des permissions effectives à la
    /// connexion, sur le serveur et sur le poste. Les lignes en base sont gardées pour ne pas casser la synchronisation des postes existants.</summary>
    public static readonly IReadOnlyList<string> PermissionsRetirees =
    [
        "presence.justifier",
        "candidat_examen.enregistrer_resultat",
        "session_examen.consulter",
        "document_enseignant.consulter",
        "document_enseignant.creer",
    ];

    /// <summary>Message unique d'un refus hors périmètre.</summary>
    public const string MessageHorsPerimetre = "Cette classe ne fait pas partie de vos classes. Seule la direction peut y accéder.";

    public const string MessageHorsCours = "Vous n'enseignez pas cette matière dans cette classe : seule la direction peut y saisir des notes.";

    public const string MessageSansFiche =
        "Votre compte n'est lié à aucune fiche enseignant : vous ne voyez aucune classe. Demandez à la direction de vérifier votre accès.";

    private readonly HashSet<(Guid ClasseId, Guid MatiereId)> _cours;
    private readonly HashSet<Guid> _titulaire;
    private readonly HashSet<Guid> _classes;

    private PerimetreEnseignant(Guid? enseignantId, IEnumerable<(Guid, Guid)> cours, IEnumerable<Guid> titulaire)
    {
        EnseignantId = enseignantId;
        _cours = [.. cours];
        _titulaire = [.. titulaire];
        _classes = [.. _cours.Select(c => c.ClasseId), .. _titulaire];
    }

    /// <summary>Null quand le compte n'est lié à aucune fiche : le périmètre est alors vide.</summary>
    public Guid? EnseignantId { get; }

    public IReadOnlyCollection<Guid> Classes => _classes;

    public IReadOnlyCollection<Guid> ClassesTitulaire => _titulaire;

    public bool PeutVoirClasse(Guid classeId) => _classes.Contains(classeId);

    public bool PeutNoter(Guid classeId, Guid matiereId) => _cours.Contains((classeId, matiereId));

    public bool EstTitulaire(Guid classeId) => _titulaire.Contains(classeId);

    public static PerimetreEnseignant Vide { get; } = new(null, [], []);

    /// <summary>Les affectations non archivées de l'enseignant, toutes années confondues (une classe d'une année passée reste consultable).</summary>
    public static PerimetreEnseignant Calculer(Guid enseignantId, IEnumerable<AffectationEnseignant> affectations)
    {
        var siennes = affectations.Where(a => a.EnseignantId == enseignantId && !a.EstSupprime).ToList();
        return new PerimetreEnseignant(
            enseignantId,
            siennes.Select(a => (a.ClasseId, a.MatiereId)),
            siennes.Where(a => a.ProfesseurPrincipal).Select(a => a.ClasseId));
    }

    /// <summary>Permissions effectives : celles du rôle, moins <see cref="PermissionsRetirees"/> pour un enseignant.</summary>
    public static IReadOnlyList<string> PermissionsEffectives(IEnumerable<string> permissions, bool estEnseignant) =>
        estEnseignant ? permissions.Where(p => !PermissionsRetirees.Contains(p)).ToList() : permissions.ToList();
}
