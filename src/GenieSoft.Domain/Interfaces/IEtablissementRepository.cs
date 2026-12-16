using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IEtablissementRepository
{
    Task<Etablissement?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    void Ajouter(Etablissement etablissement);

    /// <summary>Vrai si une école porte déjà ce code de lien des cartes (RAPPORT.md §231).</summary>
    Task<bool> ExisteCodeEcoleCarteAsync(string code, CancellationToken ct);
}
