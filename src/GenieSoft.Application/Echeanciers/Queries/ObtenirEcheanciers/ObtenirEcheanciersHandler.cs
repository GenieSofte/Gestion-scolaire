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
            CalculerStatutEffectif(e, maintenant), e.MontantReduction, e.MotifReduction, e.AnneeScolaireId)).ToList();
    }

    private static StatutEcheancier CalculerStatutEffectif(Echeancier echeancier, DateTime maintenant) =>
        echeancier.Statut == StatutEcheancier.Actif && echeancier.Echeance.HasValue && echeancier.Echeance.Value < maintenant && echeancier.Solde > 0
            ? StatutEcheancier.EnRetard
            : echeancier.Statut;
}
