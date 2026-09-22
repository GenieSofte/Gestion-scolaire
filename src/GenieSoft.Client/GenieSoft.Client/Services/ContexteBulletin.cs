using System;

namespace GenieSoft.Client.Services;

/// <summary>Transmet le bulletin à afficher à la prochaine construction de
/// BulletinViewModel — même patron que ContexteFicheMatiere/
/// ContexteFicheEnseignant, lu une seule fois par le constructeur puis remis
/// à null immédiatement.</summary>
public static class ContexteBulletin
{
    public static (Guid BulletinId, Guid EleveId)? Prochain { get; set; }
}
