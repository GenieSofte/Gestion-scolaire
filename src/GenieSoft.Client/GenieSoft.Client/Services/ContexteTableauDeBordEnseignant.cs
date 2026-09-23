using System;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'enseignant dont on veut afficher le tableau de bord à
/// la prochaine construction de TableauDeBordEnseignantViewModel — même
/// patron que ContexteEmploiDuTempsEnseignant/ContexteFicheEnseignant, lu une
/// seule fois puis remis à null.</summary>
public static class ContexteTableauDeBordEnseignant
{
    public static (Guid EnseignantId, string EnseignantNom)? Prochain { get; set; }
}
