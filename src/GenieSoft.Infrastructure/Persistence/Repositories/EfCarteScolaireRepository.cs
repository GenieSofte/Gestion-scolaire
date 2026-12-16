using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfCarteScolaireRepository : ICartesScolairesRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfCarteScolaireRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<bool> ExisteAutreCarteValableAsync(Guid etablissementId, Guid eleveId, Guid anneeScolaireId, Guid carteId, CancellationToken ct) =>
        _contexte.CartesScolaires.AnyAsync(c => c.EtablissementId == etablissementId && c.EleveId == eleveId
            && c.AnneeScolaireId == anneeScolaireId && c.Id != carteId && !c.EstSupprime && c.Statut == StatutCarteScolaire.Valable, ct);

    public Task<bool> ExisteNumeroAsync(Guid etablissementId, string numero, Guid carteId, CancellationToken ct) =>
        _contexte.CartesScolaires.AnyAsync(c => c.EtablissementId == etablissementId && c.Id != carteId && c.Numero == numero, ct);

    public Task<bool> ExisteCodeAsync(Guid etablissementId, string code, Guid carteId, CancellationToken ct) =>
        _contexte.CartesScolaires.AnyAsync(c => c.EtablissementId == etablissementId && c.Id != carteId && c.Code == code, ct);

    /// <summary>Porte anonyme : aucune école courante, donc chaque requête nomme elle-même l'école trouvée par son code.</summary>
    public async Task<VerificationCarteLue?> LirePourVerificationAsync(string codeEcole, string code, CancellationToken ct)
    {
        var ecole = await _contexte.Etablissements.AsNoTracking()
            .Where(e => e.CodeEcoleCarte == codeEcole && !e.EstSupprime)
            .Select(e => new { e.Id, Lue = new EcoleCarteLue(e.Nom, e.Ville, e.Telephone, e.LogoUrl) })
            .FirstOrDefaultAsync(ct);
        if (ecole is null) return null;

        var carte = await _contexte.CartesScolaires.AsNoTracking()
            .Where(c => c.EtablissementId == ecole.Id && c.Code == code && !c.EstSupprime)
            .Select(c => new { c.Statut, c.EleveId, c.AnneeScolaireId })
            .FirstOrDefaultAsync(ct);
        if (carte is null) return new VerificationCarteLue(ecole.Lue, null);

        var eleve = await _contexte.Eleves.AsNoTracking().Where(e => e.Id == carte.EleveId && e.EtablissementId == ecole.Id)
            .Select(e => new { e.Nom, e.Prenom, Actif = e.Actif && !e.EstSupprime }).FirstOrDefaultAsync(ct);
        var annee = await _contexte.AnneesScolaires.AsNoTracking().Where(a => a.Id == carte.AnneeScolaireId && a.EtablissementId == ecole.Id)
            .Select(a => new { a.Libelle, a.DateFin }).FirstOrDefaultAsync(ct);
        if (eleve is null || annee is null) return new VerificationCarteLue(ecole.Lue, null);

        var classe = await (from i in _contexte.Inscriptions.AsNoTracking()
                            join c in _contexte.Classes.AsNoTracking() on i.ClasseId equals c.Id
                            where i.EtablissementId == ecole.Id && i.EleveId == carte.EleveId && i.AnneeScolaireId == carte.AnneeScolaireId && !i.EstSupprime
                            select c.Nom).FirstOrDefaultAsync(ct);
        var photo = await _contexte.PhotosEleves.AsNoTracking()
            .Where(p => p.EtablissementId == ecole.Id && p.EleveId == carte.EleveId && !p.EstSupprime)
            .OrderByDescending(p => p.DeposeLe).Select(p => p.Contenu).FirstOrDefaultAsync(ct);

        return new VerificationCarteLue(ecole.Lue,
            new CarteScolaireLue(carte.Statut, eleve.Nom, eleve.Prenom, eleve.Actif, classe, annee.Libelle, annee.DateFin, photo));
    }
}
