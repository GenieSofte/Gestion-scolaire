using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'élève à afficher à la prochaine construction de
/// CarteScolaireViewModel ou CertificatViewModel, quand la navigation vient
/// du menu "…" d'une ligne d'ElevesListeViewModel ou du menu "…" d'
/// ElevesFicheViewModel — même patron que ContexteFicheEleve, lu une seule
/// fois par le constructeur puis remis à null immédiatement.</summary>
public static class ContexteDocumentEleve
{
    public static EleveLigne? Prochain { get; set; }
}
