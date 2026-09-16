using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>
/// Alimente ConnexionView (connexion.html). Reproduit les deux interactions
/// locales de la maquette (app.js n'en fait pas d'autre pour cet écran) :
/// bascule de visibilité du mot de passe, et le bouton de démonstration qui
/// affiche l'état d'erreur. "Se connecter" authentifie contre l'Api
/// (<see cref="ServiceAuthentification"/>) par défaut ; en cas de succès, la
/// session est ouverte dans <see cref="SessionUtilisateur"/> et
/// <see cref="ConnexionReussie"/> est levé — c'est
/// <see cref="GenieSoft.Client.ViewModels.MainViewModel"/> qui décide ce que
/// cet évènement signifie (même séparation des responsabilités que
/// AppShell.NavigationDemandee : cet évènement est un point d'extension, pas
/// une navigation en soi).
/// </summary>
public partial class ConnexionViewModel : ViewModelBase
{
    private const string TitreErreurParDefaut = "Identifiant ou mot de passe incorrect";
    private const string MessageErreurParDefaut =
        "Vérifiez la saisie ou utilisez « Mot de passe oublié ». Après 5 tentatives, l'accès est bloqué 15 minutes.";

    private readonly IServiceAuthentification _serviceAuthentification;

    /// <summary>
    /// Chemin par défaut : <see cref="ServiceAuthentification"/>, c'est-à-dire
    /// l'authentification en ligne via l'Api, qui rapporte un JWT et le dépose
    /// dans <see cref="SessionUtilisateur"/>. C'est ce jeton que
    /// <c>ServiceApiBase</c> attache en <c>Authorization: Bearer</c> : sans lui,
    /// les écrans qui ne se gardent que sur <c>SessionUtilisateur.EstConnecte</c>
    /// passeraient leur garde puis se feraient refuser par le serveur (401).
    ///
    /// <see cref="ServiceAuthLocale"/> (authentification hors-ligne contre la
    /// base SQLite locale) existe, est entièrement testé et reste disponible —
    /// il n'est simplement PAS encore câblé comme défaut : il ouvre une session
    /// sans jeton, et rien en production n'alimente encore la base locale. Il
    /// sera activé par un chantier ultérieur, une fois le flux de premier
    /// lancement / d'approvisionnement par synchronisation en place. Ce n'est
    /// donc pas du code mort, mais du code en attente de branchement.
    /// </summary>
    public ConnexionViewModel() : this(new ServiceAuthentification())
    {
    }

    public ConnexionViewModel(IServiceAuthentification serviceAuthentification)
    {
        _serviceAuthentification = serviceAuthentification;
    }

    /// <summary>Levé une fois la session ouverte avec succès. Évènement .NET
    /// ordinaire, pas un ICommand — même choix que Chip.Retire (voir
    /// Controls/Chip.cs) pour la même raison : ce n'est pas une action que
    /// l'utilisateur déclenche, mais un fait que ce ViewModel signale.</summary>
    public event EventHandler? ConnexionReussie;

    [ObservableProperty]
    public partial string Identifiant { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool MotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial bool ResterConnecte { get; set; } = true;

    [ObservableProperty]
    public partial bool ErreurVisible { get; set; }

    [ObservableProperty]
    public partial string ErreurTitre { get; set; } = TitreErreurParDefaut;

    [ObservableProperty]
    public partial string ErreurMessage { get; set; } = MessageErreurParDefaut;

    [ObservableProperty]
    public partial bool ConnexionEnCours { get; set; }

    [ObservableProperty]
    public partial string? IdentifiantErreur { get; set; }

    [ObservableProperty]
    public partial string? MotDePasseErreur { get; set; }

    [RelayCommand]
    private void BasculerVisibiliteMotDePasse() => MotDePasseVisible = !MotDePasseVisible;

    /// <summary>
    /// connexion.html:124-136 : masque le bandeau d'erreur, puis marque en
    /// erreur chaque champ resté vide. Si les deux champs sont remplis,
    /// appelle réellement l'Api et affiche le bandeau d'erreur (avec le
    /// message du serveur) si elle refuse la connexion.
    /// </summary>
    [RelayCommand]
    private async Task SeConnecter()
    {
        ErreurVisible = false;
        IdentifiantErreur = string.IsNullOrWhiteSpace(Identifiant) ? "Saisissez votre identifiant." : null;
        MotDePasseErreur = string.IsNullOrWhiteSpace(MotDePasse) ? "Saisissez votre mot de passe." : null;

        if (IdentifiantErreur is not null || MotDePasseErreur is not null)
            return;

        ConnexionEnCours = true;
        try
        {
            await _serviceAuthentification.SeConnecterAsync(Identifiant, MotDePasse, CancellationToken.None);
            ConnexionReussie?.Invoke(this, EventArgs.Empty);
        }
        catch (ConnexionEchoueeException ex)
        {
            ErreurTitre = TitreErreurParDefaut;
            ErreurMessage = ex.Message;
            ErreurVisible = true;
        }
        finally
        {
            ConnexionEnCours = false;
        }
    }

    /// <summary>connexion.html:145-150 (#demo-error-btn) : efface les erreurs
    /// de champ et affiche le bandeau danger, tel quel.</summary>
    [RelayCommand]
    private void AfficherErreurDemo()
    {
        IdentifiantErreur = null;
        MotDePasseErreur = null;
        ErreurTitre = TitreErreurParDefaut;
        ErreurMessage = MessageErreurParDefaut;
        ErreurVisible = true;
    }
}
