using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Salaire prévu d'un enseignant : salaire du mois, ou prix d'une heure.</summary>
public sealed record RemunerationApiDto(Guid EnseignantId, ModeRemuneration Mode, decimal Montant);

/// <summary>Paiement d'un salaire : une dépense de la catégorie « Salaires des enseignants ». <see cref="MoisPaye"/> peut être n'importe quel
/// jour du mois payé ; le service garde le 1er.</summary>
public sealed record PayerSalaireApiRequest(
    Guid EnseignantId, DateTime MoisPaye, Guid ModePaiementId, decimal Montant, DateTime DatePaiement,
    decimal? NombreHeures, string? Reference, string? Description);

/// <summary>Salaires des enseignants (spec 2026-11-03). Voir : depense.consulter ; définir un salaire prévu et payer : depense.creer.</summary>
public interface ISalairesRepository
{
    Task<IReadOnlyList<RemunerationApiDto>> ObtenirRemunerationsAsync(CancellationToken ct);
    Task<RemunerationApiDto?> ObtenirRemunerationAsync(Guid enseignantId, CancellationToken ct);
    Task DefinirRemunerationAsync(Guid enseignantId, ModeRemuneration mode, decimal montant, CancellationToken ct);
    Task<Guid> PayerSalaireAsync(PayerSalaireApiRequest requete, CancellationToken ct);
}
