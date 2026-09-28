using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un cycle actif de l'établissement (Primaire/Collège/Lycée). Aucune version HTTP
/// n'existe pour cette entité : le collègue n'a pas encore construit d'écran dessus — voir
/// Task 4 du plan hors-ligne, seule la version locale (SQLite) existe pour l'instant.</summary>
public sealed record EtablissementCycleActifApiDto(Guid Id, CycleApi Cycle, DateTime? DateActivation);

/// <summary>Corps de la requête d'activation d'un cycle.</summary>
public sealed record ActiverCycleApiRequest(CycleApi Cycle);

// CycleApi (Primaire/College/Lycee, même ordre que GenieSoft.Domain.Enums.Cycle) est déjà
// défini dans ServiceClasses.cs (fichier HTTP existant, jamais modifié — voir règles Task 4) ;
// réutilisé ici tel quel plutôt que redéfini, pour éviter un doublon CS0101 dans ce namespace.

/// <summary>Abstraction des opérations sur les cycles actifs de l'établissement (Primaire,
/// Collège, Lycée). Aucune implémentation HTTP pour l'instant (hors périmètre : pas d'écran
/// encore côté ViewModels/Views).</summary>
public interface IEtablissementCycleActifRepository
{
    Task<IReadOnlyList<EtablissementCycleActifApiDto>> ObtenirCyclesActifsAsync(CancellationToken ct);
    Task<Guid> ActiverCycleAsync(ActiverCycleApiRequest requete, CancellationToken ct);
}
