using System;
using System.Collections.Generic;

namespace GenieSoft.Client.Services;

/// <summary>L'écran d'où l'on ouvre un bulletin : « Retour » et le fil d'Ariane y ramènent (RAPPORT.md §114, E15 —
/// avant, ils renvoyaient toujours à la liste des élèves, même depuis Notes &amp; bulletins).
/// <paramref name="PreparerRetour"/> repose, juste avant la navigation de retour, le contexte dont l'écran d'origine
/// a besoin (ex. la fiche élève attend son élève dans <see cref="ContexteFicheEleve"/>).</summary>
public sealed record OrigineBulletin(string Route, string Libelle, Action? PreparerRetour = null);

/// <summary>Transmet le bulletin à afficher à la prochaine construction de
/// BulletinViewModel — même patron que ContexteFicheMatiere/
/// ContexteFicheEnseignant, lu une seule fois par le constructeur puis remis
/// à null immédiatement.</summary>
public static class ContexteBulletin
{
    public static (Guid BulletinId, Guid EleveId)? Prochain { get; set; }

    /// <summary>Écran d'origine ; null = liste des élèves (comportement d'avant).</summary>
    public static OrigineBulletin? Origine { get; set; }

    /// <summary>Bulletins de la même classe et de la même période, dans l'ordre de la liste d'origine : permet
    /// « Élève précédent / suivant » sans repasser par la liste (RAPPORT.md §114, E16). Null = élève seul.</summary>
    public static IReadOnlyList<(Guid BulletinId, Guid EleveId)>? Suite { get; set; }

    /// <summary>Pose les trois valeurs d'un coup, pour qu'un appelant n'en oublie aucune.</summary>
    public static void Ouvrir(
        (Guid BulletinId, Guid EleveId) cible, OrigineBulletin? origine,
        IReadOnlyList<(Guid BulletinId, Guid EleveId)>? suite = null)
    {
        Prochain = cible;
        Origine = origine;
        Suite = suite;
    }
}
