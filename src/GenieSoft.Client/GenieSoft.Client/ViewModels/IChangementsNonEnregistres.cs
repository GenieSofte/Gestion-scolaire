namespace GenieSoft.Client.ViewModels;

/// <summary>
/// Un écran dont l'utilisateur peut avoir saisi des modifications pas encore enregistrées (RAPPORT.md §93, F5).
/// <see cref="MainViewModel"/> le consulte AVANT de remplacer l'écran affiché : si des modifications sont en attente,
/// il demande confirmation au lieu de les perdre en silence.
/// </summary>
public interface IChangementsNonEnregistres
{
    /// <summary>Vrai si des saisies seraient perdues en quittant l'écran.</summary>
    bool ADesChangementsNonEnregistres { get; }

    /// <summary>Texte de la confirmation affichée avant de quitter (en langage clair, sans détail technique).</summary>
    string MessageAvantDeQuitter { get; }
}
