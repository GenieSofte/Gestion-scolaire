using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Persistence.Commun;

/// <summary>
/// Implémentation UNIQUE d'IRegistreEntitesSynchronisables, partagée entre
/// GenieSoftDbContext (serveur) et GenieSoftLocalDbContext (client) : les
/// deux membres utilisés ici (DbContext.FindAsync(Type,...) et
/// DbContext.Add(object)) sont définis sur la classe de base DbContext, pas
/// sur les DbContext concrets — aucune raison de dupliquer.
/// </summary>
public sealed class RegistreEntitesSynchronisablesEf : IRegistreEntitesSynchronisables
{
    private readonly DbContext _contexte;

    public RegistreEntitesSynchronisablesEf(DbContext contexte) => _contexte = contexte;

    public async Task<EntiteBase?> ObtenirParIdAsync(string nomTable, Guid id, CancellationToken ct)
    {
        var type = EntitesSynchronisables.ObtenirType(nomTable)
            ?? throw new NotSupportedException($"Table '{nomTable}' non synchronisable.");

        // Travail 10c : sans le filtre d'école, pour que PousserChangements voie la ligne d'une autre école et la REFUSE explicitement
        // (sinon : « introuvable » → tentative de création → doublon de clé). Le résultat ne sort jamais vers le client.
        return await TrouverSansFiltreAsync(_contexte, type, id, ct);
    }

    /// <summary>Comme DbContext.FindAsync (entités suivies d'abord, y compris ajoutées non enregistrées), mais SANS le filtre d'école
    /// (Travail 10c). Réservé aux contrôles d'appartenance : le résultat ne doit jamais être renvoyé au client.</summary>
    internal static Task<EntiteBase?> TrouverSansFiltreAsync(DbContext contexte, Type type, Guid id, CancellationToken ct) =>
        (Task<EntiteBase?>)Chercher.MakeGenericMethod(type).Invoke(null, [contexte, id, ct])!;

    private static readonly System.Reflection.MethodInfo Chercher =
        typeof(RegistreEntitesSynchronisablesEf).GetMethod(nameof(ChercherSansFiltreAsync), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

    private static async Task<EntiteBase?> ChercherSansFiltreAsync<T>(DbContext contexte, Guid id, CancellationToken ct) where T : EntiteBase =>
        contexte.Set<T>().Local.FirstOrDefault(e => e.Id == id)
        ?? await contexte.Set<T>().IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct);

    public void Ajouter(EntiteBase entite) => _contexte.Add(entite);
}
