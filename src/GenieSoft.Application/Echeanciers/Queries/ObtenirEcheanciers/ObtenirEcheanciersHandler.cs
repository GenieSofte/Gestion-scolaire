using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Echeanciers.Queries.ObtenirEcheanciers;

public sealed class ObtenirEcheanciersHandler : IRequestHandler<ObtenirEcheanciersQuery, IReadOnlyList<EcheancierDto>>
{
    private readonly IEcheancierRepository _echeanciers;

    public ObtenirEcheanciersHandler(IEcheancierRepository echeanciers) => _echeanciers = echeanciers;

    public async Task<IReadOnlyList<EcheancierDto>> Handle(ObtenirEcheanciersQuery request, CancellationToken ct)
    {
        var echeanciers = await _echeanciers.ObtenirTousAsync(request.EtablissementId, ct);
        var maintenant = DateTime.UtcNow;

        return echeanciers.Select(e => new EcheancierDto(
            e.Id, e.EleveId, e.TypeFraisId, e.PeriodeFraisId, e.MontantTotal, e.Echeance, e.MontantPaye, e.Solde,
            CalculerStatutEffectif(e, maintenant), e.MontantReduction, e.MotifReduction, e.AnneeScolaireId, e.Etat)).ToList();
    }

    private static StatutEcheancier CalculerStatutEffectif(Echeancier echeancier, DateTime maintenant) =>
        // Travail 1d : EnRetard n'est jamais enregistré ; il se calcule ici par la règle commune (SituationPaiement).
        echeancier.Statut == StatutEcheancier.Actif && SituationPaiement.EstEnRetard(echeancier.Solde, echeancier.Echeance, maintenant)
            ? StatutEcheancier.EnRetard
            : echeancier.Statut;
}
