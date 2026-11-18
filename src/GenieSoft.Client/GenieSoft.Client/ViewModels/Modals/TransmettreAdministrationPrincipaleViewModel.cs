using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>RAPPORT.md §154 : l'administrateur principal choisit un autre administrateur actif et confirme avec son mot de passe.
/// Rend true si le titre a été transmis. Un mot de passe faux laisse la modale ouverte, l'erreur sous le champ.</summary>
public sealed partial class TransmettreAdministrationPrincipaleViewModel : ModalViewModelBase<bool>
{
    private readonly IUtilisateurRepository _serviceUtilisateurs;

    public IReadOnlyList<UtilisateurApiDto> Candidats { get; }
    public bool AucunCandidat => Candidats.Count == 0;

    [ObservableProperty]
    public partial UtilisateurApiDto? Successeur { get; set; }

    [ObservableProperty]
    public partial string MotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool MotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial string? ErreurMotDePasse { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmerCommand))]
    public partial bool EstEnCours { get; set; }

    public TransmettreAdministrationPrincipaleViewModel(IReadOnlyList<UtilisateurApiDto> candidats, IUtilisateurRepository serviceUtilisateurs)
    {
        Candidats = candidats;
        _serviceUtilisateurs = serviceUtilisateurs;
    }

    partial void OnMotDePasseChanged(string value) => ErreurMotDePasse = null;

    [RelayCommand]
    private void BasculerVisibiliteMotDePasse() => MotDePasseVisible = !MotDePasseVisible;

    [RelayCommand(CanExecute = nameof(PeutConfirmer))]
    private async Task ConfirmerAsync()
    {
        MessageErreur = null;
        if (Successeur is null)
        {
            MessageErreur = "Choisissez l'administrateur qui deviendra administrateur principal.";
            return;
        }
        if (string.IsNullOrWhiteSpace(MotDePasse))
        {
            ErreurMotDePasse = "Saisissez votre mot de passe pour confirmer.";
            return;
        }

        EstEnCours = true;
        try
        {
            await _serviceUtilisateurs.TransmettreAdministrationPrincipaleAsync(Successeur.Id, MotDePasse, CancellationToken.None);
            MotDePasse = string.Empty;
            Fermer(true);
        }
        catch (AppelApiEchoueException ex) when (ex.CodeHttp == 400)
        {
            MotDePasse = string.Empty;
            ErreurMotDePasse = ex.Message;
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    private bool PeutConfirmer => !EstEnCours;

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours)
        {
            MotDePasse = string.Empty;
            Fermer(false);
        }
    }
}
