using System;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'élève à afficher à la prochaine construction
/// d'ElevesFicheViewModel, quand la navigation vient d'ElevesListeViewModel
/// (bouton "Ouvrir la fiche complète" du volet de consultation, Task 6). Lu
/// UNE SEULE FOIS par le constructeur d'ElevesFicheViewModel puis remis à
/// null immédiatement, pour qu'une sélection de "Fiche élève" depuis le
/// sélecteur de démonstration (MainViewModel.Ecrans) ne réutilise jamais par
/// accident le contexte d'une navigation précédente. Même précédent que
/// SessionUtilisateur/ServiceModal.Instance : aucun conteneur DI n'existe
/// dans ce projet.</summary>
public static class ContexteFicheEleve
{
    public static EleveLigne? Prochain { get; set; }

    /// <summary>Écran d'origine ; null = liste des élèves.</summary>
    public static OrigineNavigation? Origine { get; set; }

    /// <summary>Origine de la dernière fiche ouverte, mise de côté quand elle mène vers un écran qui revient ensuite à la fiche en ne
    /// transmettant que l'élève (certificat, carte scolaire, portails, reçu, bulletin) : sans elle, la fiche rouverte aurait oublié
    /// d'où l'on venait.</summary>
    private static (Guid EleveId, OrigineNavigation? Origine)? _origineConservee;

    /// <summary>Entrée « normale » vers la fiche (liste, présences…) : pose l'élève et l'origine, et oublie toute origine conservée.</summary>
    public static void Ouvrir(EleveLigne eleve, OrigineNavigation? origine)
    {
        Prochain = eleve;
        Origine = origine;
        _origineConservee = null;
    }

    public static void ConserverOrigine(Guid eleveId, OrigineNavigation? origine) => _origineConservee = (eleveId, origine);

    /// <summary>Lue une seule fois par la fiche : l'origine posée par <see cref="Ouvrir"/>, sinon celle conservée pour ce même élève.</summary>
    public static OrigineNavigation? PrendreOrigine(Guid? eleveId)
    {
        var origine = Origine ?? (_origineConservee is { } conservee && conservee.EleveId == eleveId ? conservee.Origine : null);
        Origine = null;
        return origine;
    }
}
