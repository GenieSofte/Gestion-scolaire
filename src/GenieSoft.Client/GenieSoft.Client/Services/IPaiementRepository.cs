using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des paiements de frais scolaires, portée aujourd'hui uniquement par une implémentation locale (SQLite) — aucun écran HTTP n'a jamais existé pour ce domaine.</summary>
public interface IPaiementRepository
{
    Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct);
    Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct);
}

public sealed record PaiementApiDto(
    Guid Id, Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement,
    Guid ModePaiementId, string? ReferenceTransaction, Guid? RecuId);

/// <param name="MotifRecu">Motif à inscrire sur le reçu généré (optionnel) — distinct de ReferenceTransaction (référence de transaction bancaire/mobile money). Non exposé dans le formulaire de ce lot (toujours null depuis FinancesViewModel), présent ici pour fidélité au contrat serveur (CreerPaiementRequeteApi).</param>
public sealed record CreerPaiementApiRequest(
    Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement,
    Guid ModePaiementId, string? ReferenceTransaction, string? MotifRecu);
