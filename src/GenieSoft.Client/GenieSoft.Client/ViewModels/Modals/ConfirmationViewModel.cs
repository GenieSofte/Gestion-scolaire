using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modal générique de confirmation, réutilisée pour toute
/// confirmation destructive de l'application (Archiver/Désactiver/Supprimer
/// — voir docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md).
/// Reste ouverte pendant l'exécution de <see cref="_actionSiConfirme"/> :
/// affiche un indicateur de chargement puis, en cas d'échec, un message
/// d'erreur inline SANS se fermer, pour que l'utilisateur puisse réessayer —
/// jamais un travail silencieux après fermeture immédiate.</summary>
public sealed partial class ConfirmationViewModel : ModalViewModelBase<bool>
{
    private readonly Func<CancellationToken, Task> _actionSiConfirme;
    private CancellationTokenSource? _annulationEnCours;

    public string Titre { get; }
    public string Message { get; }
    public string TexteConfirmer { get; }
    public string TexteAnnuler { get; }
    public bool EstDestructif { get; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ConfirmationViewModel(
        string titre, string message, Func<CancellationToken, Task> actionSiConfirme,
        string texteConfirmer, string texteAnnuler, bool destructif)
    {
        Titre = titre;
        Message = message;
        _actionSiConfirme = actionSiConfirme;
        TexteConfirmer = texteConfirmer;
        TexteAnnuler = texteAnnuler;
        EstDestructif = destructif;
    }

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        MessageErreur = null;
        EstEnCours = true;
        _annulationEnCours = new CancellationTokenSource();
        try
        {
            await _actionSiConfirme(_annulationEnCours.Token);
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (OperationCanceledException) when (_annulationEnCours?.IsCancellationRequested == true)
        {
            // Annulation demandée par l'utilisateur (voir Annuler ci-dessous) :
            // la modal reste ouverte, sans message d'échec — un deuxième clic
            // sur Annuler la fermera pour de bon puisque EstEnCours redevient
            // faux dans le finally ci-dessous. Le filtre `when` exclut le
            // TaskCanceledException d'un timeout HttpClient (annulation non
            // demandée par l'utilisateur) : celui-ci tombe dans le catch
            // générique ci-dessous, avec le bon message d'échec.
            MessageErreur = "Action annulée.";
        }
        catch (Exception ex)
        {
            // Filet de sécurité générique : DomainException (ex. "Grille
            // tarifaire introuvable."), HttpRequestException (Api
            // injoignable), TaskCanceledException hors annulation utilisateur
            // (timeout HttpClient), etc. — tout ce qui n'est ni
            // AppelApiEchoueException ni une annulation volontaire ne doit
            // JAMAIS s'échapper d'une commande [RelayCommand] async, sous
            // peine de remonter comme exception non observée sur le
            // dispatcher UI d'Avalonia et de faire planter le processus.
            // TraducteurErreurs (2026-10-08, RAPPORT.md §74, audit Frais de
            // scolarité) : auparavant ex.Message brut, qui pouvait laisser
            // fuiter un message technique (HttpRequestException anglais/bas
            // niveau) jusqu'à l'utilisateur — la méthode gère déjà
            // DomainException en repassant son message humain tel quel, donc
            // ce correctif ne change rien pour ce cas, seulement pour les
            // erreurs vraiment techniques. Ce composant est partagé par
            // TOUTE confirmation destructive de l'app (Archiver/Désactiver/
            // Supprimer), donc ce correctif profite à tous ses appelants.
            MessageErreur = "L'action a échoué : " + TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
            _annulationEnCours?.Dispose();
            _annulationEnCours = null;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (EstEnCours)
        {
            // Le bouton Annuler reste cliquable pendant EstEnCours
            // (ConfirmationView.axaml, Fix 2) : un premier clic ne ferme pas
            // la modal, il annule l'action en cours et laisse ConfirmerAsync
            // gérer la suite via son catch (OperationCanceledException)
            // ci-dessus. Un deuxième clic, une fois EstEnCours redevenu faux,
            // suivra le chemin normal ci-dessous.
            _annulationEnCours?.Cancel();
            return;
        }

        Fermer(false);
    }
}
