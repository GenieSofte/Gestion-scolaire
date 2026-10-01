using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfCoefficientMatiereRepository (Infrastructure) —
/// même contrat, même comportement.</summary>
public sealed class LocalCoefficientMatiereRepository : ICoefficientMatiereRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalCoefficientMatiereRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<CoefficientMatiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.CoefficientsMatiere.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId, ct);

    /// <summary>Vérifie l'existence d'un coefficient pour ce triplet matière/niveau/
    /// année — même rôle que LocalGrilleTarifaireRepository.ObtenirParCombinaisonAsync,
    /// utilisé par ServiceCoefficientsMatiereLocal pour refuser un doublon AVANT
    /// d'écrire avec un message clair. La contrainte unique existe déjà sur les DEUX
    /// bases (CoefficientMatiereConfiguration, appliquée ici comme côté serveur —
    /// GenieSoftLocalDbContext.OnModelCreating), donc un doublon est déjà refusé en
    /// pratique ; mais la DbUpdateException/SqliteException brute qui en résultait
    /// n'était jamais traduite en message humain par ServiceCoefficientsMatiereLocal,
    /// ni attrapée par MatieresFicheViewModel (dont le catch ne connaît que les
    /// erreurs HTTP) — d'où le plantage signalé par l'utilisateur plutôt qu'un
    /// message d'erreur. Cette vérification proactive l'évite entièrement, sans
    /// dépendre de la bonne traduction d'une exception technique.</summary>
    public Task<CoefficientMatiere?> ObtenirParCombinaisonAsync(Guid etablissementId, Guid matiereId, Guid niveauClasseId, Guid anneeScolaireId, CancellationToken ct) =>
        _contexte.CoefficientsMatiere.SingleOrDefaultAsync(c =>
            c.EtablissementId == etablissementId && c.MatiereId == matiereId &&
            c.NiveauClasseId == niveauClasseId && c.AnneeScolaireId == anneeScolaireId, ct);

    public async Task<IReadOnlyList<CoefficientMatiere>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.CoefficientsMatiere.Where(c => c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(CoefficientMatiere coefficientMatiere) => _contexte.CoefficientsMatiere.Add(coefficientMatiere);
}
