using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations de lecture sur les affectations
/// d'enseignants (classe + matière + professeur principal), portée
/// aujourd'hui par <see cref="ServiceAffectationsEnseignants"/> (appels HTTP
/// réels) — permet de brancher plus tard un repository local (SQLite) sans
/// changer les ViewModels qui en dépendent. Lecture seule : aucun écran ne
/// crée encore d'affectation depuis le client (POST /api/affectations-
/// enseignants existe côté Api mais n'a pas d'appelant aujourd'hui), donc pas
/// de CreerAffectationEnseignantAsync ici — contrairement à
/// IEnseignantRepository/IInscriptionRepository/IMatiereRepository qui en ont
/// un parce qu'un écran l'appelle réellement.</summary>
public interface IAffectationEnseignantRepository
{
    Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct);
}
