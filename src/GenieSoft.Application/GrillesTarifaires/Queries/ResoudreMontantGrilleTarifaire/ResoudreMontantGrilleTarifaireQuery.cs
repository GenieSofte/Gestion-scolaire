using MediatR;

namespace GenieSoft.Application.GrillesTarifaires.Queries.ResoudreMontantGrilleTarifaire;

/// <summary>Résout le montant suggéré pour un type de frais/une période donnés et la classe
/// (donc le niveau + le type d'enseignement) d'un élève — voir RAPPORT.md §74. Renvoie
/// <see langword="null"/> si rien ne s'applique (classe/établissement introuvable ou aucune
/// grille configurée) : jamais une erreur, l'assignation de frais reste possible en saisie
/// manuelle dans tous les cas.</summary>
public sealed record ResoudreMontantGrilleTarifaireQuery(Guid EtablissementId, Guid TypeFraisId, Guid PeriodeFraisId, Guid ClasseId) : IRequest<decimal?>;
