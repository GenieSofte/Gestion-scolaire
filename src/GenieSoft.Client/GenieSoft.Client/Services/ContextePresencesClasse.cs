using System;

namespace GenieSoft.Client.Services;

/// <summary>Transmet la classe à présélectionner à la prochaine construction de
/// PresencesViewModel, quand la navigation vient du bouton "Faire l'appel" de la
/// fiche classe (Point 7.1 de l'audit) — même patron que ContexteEmploiDuTempsClasse,
/// lu une seule fois par le constructeur puis remis à null immédiatement.</summary>
public static class ContextePresencesClasse
{
    public static Guid? Prochain { get; set; }
}
