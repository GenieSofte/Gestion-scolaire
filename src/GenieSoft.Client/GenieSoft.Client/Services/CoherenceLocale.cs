using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Travail 23 : les règles de <see cref="CoherenceLiens"/> appliquées sur le poste hors ligne, avant d'écrire. Le refus est
/// immédiat, sans attendre la synchronisation ; le serveur refait le même contrôle. Un élément introuvable n'est pas jugé ici
/// (le service appelant a ses propres messages).</summary>
public static class CoherenceLocale
{
    public static async Task VerifierAffectationAsync(GenieSoftLocalDbContext contexte, Guid enseignantId, Guid classeId, Guid matiereId, Guid anneeId, CancellationToken ct)
    {
        var classe = await contexte.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == classeId, ct);
        if (classe is null) return;
        var enseigne = await contexte.EnseignantsMatieres.AnyAsync(m => m.EnseignantId == enseignantId && m.MatiereId == matiereId && !m.EstSupprime, ct);
        Refuser(CoherenceLiens.Affectation(classe.AnneeScolaireId, anneeId, classe.Nom, enseigne, await NomEnseignantAsync(contexte, enseignantId, ct), await NomMatiereAsync(contexte, matiereId, ct)));
    }

    public static async Task VerifierCreneauAsync(GenieSoftLocalDbContext contexte, Guid classeId, Guid matiereId, Guid enseignantId, Guid anneeId, CancellationToken ct)
    {
        var classe = await contexte.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == classeId, ct);
        if (classe is null) return;
        var affecte = await contexte.AffectationsEnseignants.AnyAsync(a => !a.EstSupprime && a.ClasseId == classeId && a.MatiereId == matiereId
            && a.EnseignantId == enseignantId && a.AnneeScolaireId == anneeId, ct);
        Refuser(CoherenceLiens.Creneau(affecte, $"la classe « {classe.Nom} »",
            await NomMatiereAsync(contexte, matiereId, ct), await NomEnseignantAsync(contexte, enseignantId, ct)));
    }

    public static async Task VerifierEvaluationAsync(GenieSoftLocalDbContext contexte, Guid classeId, Guid matiereId, Guid periodeId, CancellationToken ct)
    {
        var classe = await contexte.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == classeId, ct);
        var periode = await contexte.PeriodesNotation.AsNoTracking().FirstOrDefaultAsync(p => p.Id == periodeId, ct);
        if (classe is null || periode is null) return;
        var enseignee = await contexte.AffectationsEnseignants.AnyAsync(a => !a.EstSupprime && a.ClasseId == classeId && a.MatiereId == matiereId
            && a.AnneeScolaireId == classe.AnneeScolaireId, ct);
        Refuser(CoherenceLiens.Evaluation(classe.AnneeScolaireId, periode.AnneeScolaireId, classe.Nom, enseignee, await NomMatiereAsync(contexte, matiereId, ct)));
    }

    public static async Task VerifierInscriptionAsync(GenieSoftLocalDbContext contexte, Guid classeId, Guid anneeId, CancellationToken ct)
    {
        var classe = await contexte.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == classeId, ct);
        if (classe is not null) Refuser(CoherenceLiens.Inscription(classe.AnneeScolaireId, anneeId, classe.Nom));
    }

    public static async Task VerifierClasseAsync(GenieSoftLocalDbContext contexte, Guid niveauId, Cycle cycle, CancellationToken ct)
    {
        var niveau = await contexte.NiveauxClasses.AsNoTracking().FirstOrDefaultAsync(n => n.Id == niveauId, ct);
        if (niveau is not null) Refuser(CoherenceLiens.Classe(cycle, niveau.Cycle, niveau.Nom));
    }

    /// <summary>Nom de classe unique dans son année, toutes écritures confondues (« 3e A » = « 3ème A ») : même règle qu'à la
    /// synchronisation (RAPPORT.md §237). Les classes archivées et la classe elle-même (<paramref name="ignorerId"/>) ne comptent pas.</summary>
    public static async Task VerifierNomClasseAsync(GenieSoftLocalDbContext contexte, Guid anneeId, string nom, Guid ignorerId, CancellationToken ct)
    {
        var classesDeLAnnee = await contexte.Classes.AsNoTracking().Where(c => c.AnneeScolaireId == anneeId).ToListAsync(ct);
        Refuser(ReglesNomClasse.Doublon(nom, anneeId, ignorerId, classesDeLAnnee));
    }

    private static void Refuser(string? refus)
    {
        if (refus is not null) throw new DomainException(refus);
    }

    private static async Task<string> NomMatiereAsync(GenieSoftLocalDbContext contexte, Guid id, CancellationToken ct) =>
        await contexte.Matieres.AsNoTracking().Where(m => m.Id == id).Select(m => m.Nom).FirstOrDefaultAsync(ct) ?? "cette matière";

    private static async Task<string> NomEnseignantAsync(GenieSoftLocalDbContext contexte, Guid id, CancellationToken ct) =>
        await contexte.Enseignants.AsNoTracking().Where(e => e.Id == id).Select(e => e.Prenom + " " + e.Nom).FirstOrDefaultAsync(ct) ?? "Cet enseignant";
}
