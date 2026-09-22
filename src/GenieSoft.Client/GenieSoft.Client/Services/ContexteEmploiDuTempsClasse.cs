using System;

namespace GenieSoft.Client.Services;

/// <summary>Transmet la classe à afficher à la prochaine construction
/// d'EmploiDuTempsViewModel, quand la navigation vient du bouton "Emploi du
/// temps" d'une classe (carte ou fiche) — même patron que ContexteFicheEleve,
/// lu une seule fois par le constructeur puis remis à null immédiatement.</summary>
public static class ContexteEmploiDuTempsClasse
{
    public static (Guid ClasseId, string ClasseNom)? Prochain { get; set; }
}
