using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Interfaces;

/// <summary>
/// Audit de sécurité d'avant le pilote (2026-10-30, S-1) : la synchronisation range une ligne poussée dans l'école du jeton, mais ses liens
/// (élève, classe, statut, auteur…) arrivent tels quels du poste. Ce contrôle vérifie, d'après les clés étrangères du schéma, que chaque
/// fiche liée appartient à cette école ou est une donnée commune (ligne système). Au seul usage de la poussée générique.
/// </summary>
public interface IControleReferencesEtablissement
{
    /// <summary>Le nom de la première fiche liée qui appartient à une autre école que <paramref name="etablissementId"/> ; null si aucune.</summary>
    Task<string?> TrouverLienVersUneAutreEcoleAsync(EntiteBase entite, Guid etablissementId, CancellationToken ct);
}
