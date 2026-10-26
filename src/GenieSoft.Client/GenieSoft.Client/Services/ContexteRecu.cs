using System;

namespace GenieSoft.Client.Services;

/// <summary>Transmet le reçu à afficher à la prochaine construction de
/// RecuViewModel — même patron que ContexteBulletin/ContexteFicheEleve, lu
/// une seule fois par le constructeur puis remis à null immédiatement.</summary>
public static class ContexteRecu
{
    public static Guid? Prochain { get; set; }

    /// <summary>Écran d'origine ; null = liste des élèves.</summary>
    public static OrigineNavigation? Origine { get; set; }

    /// <summary>Pose le reçu et son écran d'origine d'un coup, pour qu'un appelant n'oublie pas l'origine.</summary>
    public static void Ouvrir(Guid recuId, OrigineNavigation? origine)
    {
        Prochain = recuId;
        Origine = origine;
    }
}
