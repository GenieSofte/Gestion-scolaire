using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IAppareilRepository
{
    Task<Appareil?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Appareil>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Appareil appareil);

    /// <summary>Recherche une précédente inscription (un AUTRE AppareilId) partageant cette
    /// empreinte matérielle, sur son emplacement principal OU secondaire — corrige Critique
    /// #2 de la 2e revue finale (2026-10-13) : sans cette recherche, un AppareilId qui
    /// change (fichier appareil-id.txt supprimé, réinstallation...) fait repartir la même
    /// machine physique sur un cycle EnAttente/72h entièrement frais, sans mémoire d'un
    /// éventuel Refuse déjà posé sur cette empreinte — contournement trivial du caractère
    /// permanent de Refuse. Exclut explicitement l'AppareilId en cours de création
    /// (<paramref name="exclureAppareilId"/>) pour ne jamais se retrouver soi-même.</summary>
    Task<Appareil?> ObtenirParEmpreinteAsync(Guid etablissementId, string empreinteMaterielle, Guid exclureAppareilId, CancellationToken ct);
}
