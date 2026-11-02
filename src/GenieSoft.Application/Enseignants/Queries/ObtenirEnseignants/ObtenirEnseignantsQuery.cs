using MediatR;

namespace GenieSoft.Application.Enseignants.Queries.ObtenirEnseignants;

/// <summary><paramref name="VoitNumeroCarteIdentite"/> : vrai pour les comptes qui peuvent créer ou modifier un enseignant
/// (<see cref="AccesNumeroCarteIdentite"/>) ; sinon le numéro de carte d'identité est rendu vide.</summary>
public sealed record ObtenirEnseignantsQuery(Guid EtablissementId, bool VoitNumeroCarteIdentite = false) : IRequest<IReadOnlyList<EnseignantDto>>;
