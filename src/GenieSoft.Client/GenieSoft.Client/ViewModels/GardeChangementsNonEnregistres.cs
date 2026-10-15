using System;
using System.Threading.Tasks;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels;

/// <summary>
/// Décide si l'on peut quitter l'écran affiché sans perdre de saisies (RAPPORT.md §93, F5). Extrait de
/// <see cref="MainViewModel"/> pour être testable sans le conteneur d'injection complet que ce dernier exige.
/// </summary>
public static class GardeChangementsNonEnregistres
{
    /// <summary>Vrai si l'on peut quitter : l'écran n'a rien en attente, OU l'utilisateur a confirmé vouloir quitter quand
    /// même. Faux s'il préfère rester — ou si une autre modale est déjà ouverte : on ne perd jamais des saisies sans avoir
    /// obtenu un « oui » explicite.</summary>
    /// <param name="contenu">Le ViewModel de l'écran actuellement affiché (ou null).</param>
    public static async Task<bool> PeutQuitterAsync(object? contenu, IServiceModal modal)
    {
        if (contenu is not IChangementsNonEnregistres { ADesChangementsNonEnregistres: true } garde)
        {
            return true;
        }

        try
        {
            return await modal.ConfirmerAsync(
                "Quitter sans enregistrer ?", garde.MessageAvantDeQuitter, _ => Task.CompletedTask,
                texteConfirmer: "Quitter sans enregistrer", texteAnnuler: "Rester ici", destructif: true);
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
