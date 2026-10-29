using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>
/// Périmètre de l'enseignant connecté (RAPPORT.md §143), lu dans la base du poste : sa fiche (liée à son compte), puis ses affectations.
/// <list type="bullet">
/// <item>Null pour tout autre rôle : l'accès suit alors les seules permissions.</item>
/// <item>Toujours restrictif en cas de doute : un enseignant sans fiche liée, ou dont la fiche n'est pas encore arrivée sur le poste,
/// a un périmètre vide (il ne voit aucune classe), jamais l'école entière.</item>
/// </list>
/// Calculé une fois par session et recalculé après chaque synchronisation (<see cref="Invalider"/>) : une nouvelle affectation apparaît
/// sans avoir à se reconnecter.
/// </summary>
public static class PerimetreSession
{
    public static async Task<PerimetreEnseignant?> ObtenirAsync(GenieSoftLocalDbContext contexte, CancellationToken ct)
    {
        if (!SessionUtilisateur.EstEnseignant) return null;
        if (SessionUtilisateur.Perimetre is { } connu) return connu;

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var utilisateurId = SessionUtilisateur.UtilisateurId;
        var enseignantId = await contexte.Enseignants.AsNoTracking()
            .Where(e => e.EtablissementId == etablissementId && e.UtilisateurId == utilisateurId)
            .Select(e => (System.Guid?)e.Id)
            .FirstOrDefaultAsync(ct);

        var perimetre = PerimetreEnseignant.Vide;
        if (enseignantId is { } id)
        {
            var affectations = await contexte.AffectationsEnseignants.AsNoTracking()
                .Where(a => a.EtablissementId == etablissementId && a.EnseignantId == id)
                .ToListAsync(ct);
            perimetre = PerimetreEnseignant.Calculer(id, affectations);
        }

        SessionUtilisateur.Perimetre = perimetre;
        return perimetre;
    }

    /// <summary>Même chose, avec sa propre connexion à la base.</summary>
    public static async Task<PerimetreEnseignant?> ObtenirAsync(CancellationToken ct)
    {
        if (!SessionUtilisateur.EstEnseignant) return null;
        if (SessionUtilisateur.Perimetre is { } connu) return connu;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await ObtenirAsync(contexte, ct);
    }

    /// <summary>Refuse une écriture hors du périmètre (classe), avec le message unique.</summary>
    public static async Task ExigerClasseAsync(GenieSoftLocalDbContext contexte, System.Guid classeId, CancellationToken ct)
    {
        if (await ObtenirAsync(contexte, ct) is { } p && !p.PeutVoirClasse(classeId))
            throw new DomainException(PerimetreEnseignant.MessageHorsPerimetre);
    }

    /// <summary>Refuse une note ou une évaluation hors des couples (classe, matière) de l'enseignant.</summary>
    public static async Task ExigerCoursAsync(GenieSoftLocalDbContext contexte, System.Guid classeId, System.Guid matiereId, CancellationToken ct)
    {
        if (await ObtenirAsync(contexte, ct) is { } p && !p.PeutNoter(classeId, matiereId))
            throw new DomainException(PerimetreEnseignant.MessageHorsCours);
    }

    /// <summary>Élèves inscrits dans une classe du périmètre (null : pas de restriction).</summary>
    public static async Task<System.Collections.Generic.HashSet<System.Guid>?> ElevesVisiblesAsync(GenieSoftLocalDbContext contexte, CancellationToken ct)
    {
        if (await ObtenirAsync(contexte, ct) is not { } p) return null;
        var classes = p.Classes.ToList();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var eleves = await contexte.Inscriptions.AsNoTracking()
            .Where(i => i.EtablissementId == etablissementId && !i.EstSupprime && classes.Contains(i.ClasseId))
            .Select(i => i.EleveId)
            .ToListAsync(ct);
        return eleves.ToHashSet();
    }

    /// <summary>Refuse l'accès à un élève hors des classes de l'enseignant.</summary>
    public static async Task ExigerEleveAsync(GenieSoftLocalDbContext contexte, System.Guid eleveId, CancellationToken ct)
    {
        if (await ElevesVisiblesAsync(contexte, ct) is { } visibles && !visibles.Contains(eleveId))
            throw new DomainException("Cet élève n'est dans aucune de vos classes. Seule la direction peut consulter son dossier.");
    }

    public static void Invalider() => SessionUtilisateur.Perimetre = null;
}
