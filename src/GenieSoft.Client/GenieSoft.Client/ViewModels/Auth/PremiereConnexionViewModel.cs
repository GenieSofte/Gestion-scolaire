using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>
/// Alimente PremiereConnexionView (premiere-connexion.html) : changement de
/// mot de passe obligatoire à la première connexion (ou après une
/// réinitialisation par un administrateur).
///
/// Câblée le 2026-09-23 (câblage sur données réelles) : appelle désormais
/// réellement IUtilisateurRepository.ChangerMonMotDePasseAsync (même
/// contrat que l'écran Paramètres) avec le mot de passe actuel transmis via
/// ContextePremiereConnexion.MotDePasseActuel (jamais redemandé à l'écran),
/// puis lève MotDePasseDefini — c'est MainViewModel qui décide ce que cet
/// évènement signifie (même séparation des responsabilités que
/// ConnexionViewModel.ConnexionReussie).
/// </summary>
public partial class PremiereConnexionViewModel : ViewModelBase
{
    private readonly IUtilisateurRepository _serviceUtilisateurs;
    private readonly string _motDePasseActuel;

    public PremiereConnexionViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IUtilisateurRepository>())
    {
    }

    public PremiereConnexionViewModel(IUtilisateurRepository serviceUtilisateurs)
    {
        _serviceUtilisateurs = serviceUtilisateurs;
        _motDePasseActuel = ContextePremiereConnexion.MotDePasseActuel ?? string.Empty;
        ContextePremiereConnexion.MotDePasseActuel = null;
    }

    /// <summary>Levé une fois le mot de passe changé avec succès côté
    /// serveur. Évènement .NET ordinaire, pas un ICommand — même choix que
    /// ConnexionViewModel.ConnexionReussie.</summary>
    public event EventHandler? MotDePasseDefini;

    [ObservableProperty]
    public partial string NouveauMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool NouveauMotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial string? NouveauMotDePasseErreur { get; set; }

    [ObservableProperty]
    public partial string ConfirmerMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool ConfirmerMotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial string? ConfirmerMotDePasseErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? ErreurServeur { get; set; }

    [RelayCommand]
    private void BasculerVisibiliteNouveauMotDePasse() => NouveauMotDePasseVisible = !NouveauMotDePasseVisible;

    [RelayCommand]
    private void BasculerVisibiliteConfirmerMotDePasse() => ConfirmerMotDePasseVisible = !ConfirmerMotDePasseVisible;

    [RelayCommand]
    private async Task DefinirMotDePasseAsync()
    {
        var vide = string.IsNullOrWhiteSpace(NouveauMotDePasse);
        var neCorrespondPas = !vide && NouveauMotDePasse != ConfirmerMotDePasse;

        NouveauMotDePasseErreur = vide ? "Saisissez un nouveau mot de passe." : null;
        ConfirmerMotDePasseErreur = neCorrespondPas ? "Les mots de passe ne correspondent pas." : null;
        ErreurServeur = null;

        if (NouveauMotDePasseErreur is not null || ConfirmerMotDePasseErreur is not null) return;

        EstEnCours = true;
        try
        {
            await _serviceUtilisateurs.ChangerMonMotDePasseAsync(
                new ChangerMotDePasseApiRequest(_motDePasseActuel, NouveauMotDePasse), CancellationToken.None);
            MotDePasseDefini?.Invoke(this, EventArgs.Empty);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurServeur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurServeur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }
}
