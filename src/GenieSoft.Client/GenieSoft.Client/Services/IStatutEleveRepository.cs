using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les statuts d'élève, portée
/// aujourd'hui par <see cref="ServiceStatutsEleves"/> (appels HTTP réels) —
/// permet de brancher plus tard un repository local (SQLite) sans changer les
/// ViewModels qui en dépendent.</summary>
public interface IStatutEleveRepository
{
    Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct);

    /// <summary>Crée un statut d'élève propre à l'établissement du poste
    /// courant (2026-10-02, RAPPORT.md §39.19 — écran "Statuts des élèves"
    /// de Paramètres). Seule opération d'écriture que l'Api expose encore
    /// pour les statuts d'élève : pas de modification ni d'archivage
    /// (aucun endpoint PUT/DELETE n'existe pour cette ressource).</summary>
    Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct);
}
