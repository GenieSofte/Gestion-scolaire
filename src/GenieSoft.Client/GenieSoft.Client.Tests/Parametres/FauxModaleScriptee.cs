using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Tests.Parametres;

/// <summary>Remplace le ServiceModal en REJOUANT l'interaction de l'utilisateur : la modale est rattachée comme le fait le vrai service, puis un script (saisir un
/// montant, cliquer « Enregistrer »…) s'exécute contre son ViewModel, et le résultat est celui avec lequel la modale s'est fermée. Contrairement à
/// <see cref="FauxServiceModal"/>, qui renvoie un résultat préparé sans jamais exécuter le ViewModel, ce faux éprouve donc aussi les règles de la modale.
/// Si le script ne ferme pas la modale, c'est une annulation.</summary>
internal sealed class FauxModaleScriptee : IServiceModal
{
    public object? ModalActif => null;

    public object? DerniereModale { get; private set; }

    public int NombreOuvertures { get; private set; }

    /// <summary>Interaction de l'utilisateur avec la modale ouverte ; reçoit son ViewModel.</summary>
    public Func<object, Task>? Script { get; set; }

    public bool ReponseConfirmation { get; set; }

    public List<(string Titre, string Message, string TexteConfirmer, bool Destructif)> Confirmations { get; } = [];

    public Exception? DerniereErreurAction { get; private set; }

    public async Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel)
    {
        NombreOuvertures++;
        DerniereModale = viewModel;

        var fermeture = new TaskCompletionSource<TResult?>();
        viewModel.Rattacher(resultat => fermeture.TrySetResult(resultat));

        if (Script is not null)
        {
            await Script(viewModel);
        }

        fermeture.TrySetResult(default);
        return await fermeture.Task;
    }

    public async Task<bool> ConfirmerAsync(string titre, string message, Func<CancellationToken, Task> actionSiConfirme,
        string texteConfirmer = "Confirmer", string texteAnnuler = "Annuler", bool destructif = false)
    {
        Confirmations.Add((titre, message, texteConfirmer, destructif));
        if (!ReponseConfirmation) return false;

        try
        {
            await actionSiConfirme(CancellationToken.None);
            return true;
        }
        catch (Exception ex)
        {
            DerniereErreurAction = ex;
            return false;
        }
    }
}
