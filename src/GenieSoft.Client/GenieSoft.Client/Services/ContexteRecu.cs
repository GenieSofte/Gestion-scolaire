using System;

namespace GenieSoft.Client.Services;

/// <summary>Transmet le reçu à afficher à la prochaine construction de
/// RecuViewModel — même patron que ContexteBulletin/ContexteFicheEleve, lu
/// une seule fois par le constructeur puis remis à null immédiatement.</summary>
public static class ContexteRecu
{
    public static Guid? Prochain { get; set; }
}
