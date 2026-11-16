using MediatR;

namespace GenieSoft.Application.Echeanciers.Commands.CreerEcheanciers;

/// <summary>Une période sélectionnée, avec sa propre échéance éditable —
/// voir la maquette du Point 13.1 de l'audit (montant unique, échéances
/// distinctes par période).</summary>
public sealed record EcheancePeriodeItem(Guid PeriodeFraisId, DateTime? Echeance);

/// <summary>Assigne un même type de frais sur plusieurs périodes en une
/// seule opération transactionnelle (Point 13.1 de l'audit) — remplace la
/// répétition manuelle de <see cref="GenieSoft.Application.Echeanciers.Commands.CreerEcheancier.CreerEcheancierCommand"/>
/// une fois par période.</summary>
public sealed record CreerEcheanciersCommand(
    Guid EtablissementId, Guid EleveId, Guid TypeFraisId, decimal MontantTotal,
    IReadOnlyList<EcheancePeriodeItem> Periodes, decimal MontantReduction = 0m, string? MotifReduction = null,
    Guid? AnneeScolaireId = null)
    : IRequest<IReadOnlyList<Guid>>;
