namespace GenieSoft.Domain.Interfaces;

/// <summary>Registre des cartes scolaires, côté serveur (RAPPORT.md §127.6-D) : sert à revalider au push qu'un élève n'a qu'une carte valable
/// par année, même quand deux postes hors ligne en ont émis une chacun.</summary>
public interface ICartesScolairesRepository
{
    /// <summary>Vrai si l'élève a, pour l'année, une carte valable autre que <paramref name="carteId"/>.</summary>
    Task<bool> ExisteAutreCarteValableAsync(Guid etablissementId, Guid eleveId, Guid anneeScolaireId, Guid carteId, CancellationToken ct);

    /// <summary>Vrai si une autre carte de l'établissement porte déjà ce numéro (§221 : un matricule corrigé peut être réattribué).</summary>
    Task<bool> ExisteNumeroAsync(Guid etablissementId, string numero, Guid carteId, CancellationToken ct);
}
