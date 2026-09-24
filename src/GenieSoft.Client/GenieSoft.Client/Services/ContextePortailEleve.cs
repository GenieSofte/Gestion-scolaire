using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'élève à afficher à la prochaine construction de
/// PortailEleveViewModel/PortailParentViewModel, quand la navigation vient
/// d'ElevesFicheViewModel (menu "…", VoirPortailEleveCommand/
/// VoirPortailParentCommand — accès ADMIN uniquement, PAS un self-service
/// élève/parent). Lu UNE SEULE FOIS puis remis à null — même patron que
/// ContexteFicheEleve/ContexteTableauDeBordEnseignant.</summary>
public static class ContextePortailEleve
{
    public static EleveLigne? Prochain { get; set; }
}
