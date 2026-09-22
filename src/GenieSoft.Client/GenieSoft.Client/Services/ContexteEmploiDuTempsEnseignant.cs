using System;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'enseignant dont on veut afficher l'emploi du temps à
/// la prochaine construction d'EmploiDuTempsEnseignantViewModel — même patron
/// que ContexteEmploiDuTempsClasse, lu une seule fois puis remis à null.</summary>
public static class ContexteEmploiDuTempsEnseignant
{
    public static (Guid EnseignantId, string EnseignantNom)? Prochain { get; set; }
}
