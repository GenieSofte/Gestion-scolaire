using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ICodeSecoursRepository
{
    /// <summary>Tous les codes de la série en cours du compte, utilisés ou non.</summary>
    Task<IReadOnlyList<CodeSecours>> ObtenirParUtilisateurAsync(Guid utilisateurId, Guid etablissementId, CancellationToken ct);

    void Ajouter(CodeSecours code);

    void Supprimer(CodeSecours code);
}
