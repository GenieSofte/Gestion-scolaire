using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.GrillesTarifaires.Commands.CreerGrilleTarifaire;

public sealed record CreerGrilleTarifaireCommand(
    Guid EtablissementId, Guid TypeFraisId, Guid PeriodeFraisId, Secteur Secteur, TypeEnseignement TypeEnseignement, decimal Montant,
    Guid? NiveauClasseId = null) : IRequest<Guid>;
