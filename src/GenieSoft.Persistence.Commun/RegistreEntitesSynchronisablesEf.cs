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

        return (EntiteBase?)await _contexte.FindAsync(type, [id], ct);
    }

    public void Ajouter(EntiteBase entite) => _contexte.Add(entite);
}
