using MediatR;

namespace GenieSoft.Application.Echeanciers.Queries.ObtenirAssignationsParEleve;

/// <summary>Nombre d'échéanciers (toutes périodes et tous types de frais confondus)
/// d'un élève actif — 0 pour un élève n'ayant jamais reçu d'assignation (Point 13.2
/// de l'audit : la vue existante, FinancesViewModel.RafraichirLignes, ne groupe que
/// sur les élèves ayant déjà au moins un échéancier, un élève sans aucun n'apparaît
/// dans aucune ligne).</summary>
public sealed record AssignationEleveDto(Guid EleveId, int NombreAssignations);

/// <summary>Point 13.2 de l'audit (traçabilité, historique) — une ligne par élève ACTIF
/// de l'établissement (pas seulement ceux ayant déjà un échéancier), avec son nombre
/// d'assignations reçues.</summary>
public sealed record ObtenirAssignationsParEleveQuery(Guid EtablissementId) : IRequest<IReadOnlyList<AssignationEleveDto>>;
