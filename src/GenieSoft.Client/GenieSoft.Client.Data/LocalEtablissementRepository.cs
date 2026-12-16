using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEtablissementRepository — cas particulier du
/// registre de synchronisation : Etablissement N'EST PAS une EntiteEtablissement,
/// c'est l'établissement lui-même (Id == EtablissementId partout ailleurs dans le
/// système), une seule ligne par établissement. Jamais créé ici : il naît côté
/// serveur à l'amorçage (POST api/amorcage/etablissement) puis descend par
/// synchronisation comme toute autre entité du registre.</summary>
public sealed class LocalEtablissementRepository : IEtablissementRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEtablissementRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Etablissement?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.Etablissements.SingleOrDefaultAsync(e => e.Id == id, ct);

    public void Ajouter(Etablissement etablissement) => _contexte.Etablissements.Add(etablissement);

    public Task<bool> ExisteCodeEcoleCarteAsync(string code, CancellationToken ct) =>
        _contexte.Etablissements.AnyAsync(e => e.CodeEcoleCarte == code, ct);
}
