using GenieSoft.Client.ViewModels.Classes;

namespace GenieSoft.Client.Services;

/// <summary>Transmet la classe à afficher à la prochaine construction de
/// ClassesFicheViewModel, quand la navigation vient de
/// ClassesListeViewModel (bouton "Ouvrir la fiche complète" du volet de
/// consultation) — même patron que ContexteFicheEleve/ContexteFicheEnseignant,
/// lu une seule fois par le constructeur puis remis à null immédiatement.</summary>
public static class ContexteFicheClasse
{
    public static ClasseCarte? Prochain { get; set; }

    /// <summary>Écran d'origine ; null = liste des classes.</summary>
    public static OrigineNavigation? Origine { get; set; }
}
