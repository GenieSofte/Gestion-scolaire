using GenieSoft.Domain.Entities;

namespace GenieSoft.Application.SessionsExamen;

/// <summary>Logique partagée entre <see cref="Queries.DetecterNouveauxCandidats.DetecterNouveauxCandidatsHandler"/>
/// (sonde en lecture, pour l'affichage) et <see cref="Commands.AjouterCandidatsDetectes.AjouterCandidatsDetectesHandler"/>
/// (ré-exécutée au moment de l'application, pour ne jamais faire confiance à une liste
/// potentiellement périmée transmise par le client) — Point 12.3 de l'audit (détection
/// automatique des inscriptions). Un élève inscrit dans une classe déjà représentée dans la
/// session, mais pas encore candidat, est "détecté" — exactement le même filtre "élève actif"
/// que <see cref="Commands.CreerSessionExamen.CreerSessionExamenHandler"/>/
/// <see cref="Commands.AjouterClasseSessionExamen.AjouterClasseSessionExamenHandler"/>.</summary>
public static class DetectionNouveauxCandidats
{
    public static Dictionary<Guid, Guid> Detecter(
        IReadOnlyList<CandidatExamen> candidatsExistants, IReadOnlyList<Inscription> inscriptions, IReadOnlyList<Eleve> eleves)
    {
        var classesDejaIncluses = candidatsExistants.Select(c => c.ClasseId).ToHashSet();
        var eleveIdsExistants = candidatsExistants.Select(c => c.EleveId).ToHashSet();
        var elevesParId = eleves.ToDictionary(e => e.Id);

        var detectes = new Dictionary<Guid, Guid>();
        foreach (var inscription in inscriptions)
        {
            if (!classesDejaIncluses.Contains(inscription.ClasseId)) continue;
            if (eleveIdsExistants.Contains(inscription.EleveId)) continue;
            if (!elevesParId.TryGetValue(inscription.EleveId, out var eleve) || !eleve.Actif) continue;

            detectes.TryAdd(inscription.EleveId, inscription.ClasseId);
        }

        return detectes;
    }
}
