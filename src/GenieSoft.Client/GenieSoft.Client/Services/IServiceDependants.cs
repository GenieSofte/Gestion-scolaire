using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Interroge ce qui dépend d'un élément avant de l'archiver (RAPPORT.md §96, Phase 1), pour que l'interface refuse AVANT
/// d'afficher une confirmation qui n'aboutirait pas. Les services locaux appliquent la MÊME règle au moment d'archiver : cette
/// interface n'est qu'une commodité d'affichage, jamais la seule protection.</summary>
public interface IServiceDependants
{
    Task<DependantsArchivage> PourAnneeAsync(Guid anneeScolaireId, CancellationToken ct);

    Task<DependantsArchivage> PourPeriodeAsync(Guid periodeNotationId, CancellationToken ct);

    Task<DependantsArchivage> PourNiveauAsync(Guid niveauClasseId, CancellationToken ct);

    Task<DependantsArchivage> PourTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct);

    Task<DependantsArchivage> PourFiliereAsync(Guid filiereId, CancellationToken ct);
}
