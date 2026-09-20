using GenieSoft.Client.ViewModels.Matieres;

namespace GenieSoft.Client.Services;

/// <summary>Transmet la matière à afficher à la prochaine construction de
/// MatieresFicheViewModel, quand la navigation vient de
/// MatieresListeViewModel ("Voir la fiche" du menu de ligne ou "Ouvrir la
/// fiche complète" de la modale d'aperçu) — même patron que
/// ContexteFicheClasse/ContexteFicheEnseignant, lu une seule fois par le
/// constructeur puis remis à null immédiatement.</summary>
public static class ContexteFicheMatiere
{
    public static MatiereLigne? Prochain { get; set; }
}
