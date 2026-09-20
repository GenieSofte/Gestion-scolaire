using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Statut d'un échéancier. L'ordre DOIT rester identique à
/// GenieSoft.Domain.Enums.StatutEcheancier (cast direct entre les deux).</summary>
public enum StatutEcheancierApi
{
    Actif,
    Solde,
    EnRetard,
}

/// <summary>Abstraction des échéanciers de frais scolaires, lecture seule dans ce lot — aucun écran ne crée d'échéancier, seulement des paiements contre des échéanciers déjà existants.</summary>
public interface IEcheancierRepository
{
    Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct);
}

public sealed record EcheancierApiDto(
    Guid Id, Guid EleveId, Guid TypeFraisId, Guid PeriodeFraisId,
    decimal MontantTotal, DateTime? Echeance, decimal MontantPaye, decimal Solde, StatutEcheancierApi Statut);
