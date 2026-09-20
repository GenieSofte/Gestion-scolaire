using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des modes de paiement (ex. "Espèces", "Mobile Money"), lecture seule — aucun écran ne crée de mode de paiement dans ce lot.</summary>
public interface IModePaiementRepository
{
    Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct);
}

public sealed record ModePaiementApiDto(Guid Id, string Code, string Libelle, bool Systeme);
