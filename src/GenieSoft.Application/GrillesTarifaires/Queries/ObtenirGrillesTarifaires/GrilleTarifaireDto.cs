using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.GrillesTarifaires.Queries.ObtenirGrillesTarifaires;

public sealed record GrilleTarifaireDto(
    Guid Id, Guid TypeFraisId, string TypeFraisNom, Guid PeriodeFraisId, string PeriodeFraisLibelle,
    Secteur Secteur, TypeEnseignement TypeEnseignement, decimal Montant,
    Guid? NiveauClasseId = null, string? NiveauClasseNom = null);
