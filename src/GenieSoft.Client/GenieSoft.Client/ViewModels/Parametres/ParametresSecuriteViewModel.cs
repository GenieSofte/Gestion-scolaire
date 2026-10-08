using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Onglet « Compte et sécurité » de Paramètres (renommé le 2026-09-21,
/// ex-« Sécurité »), extrait de ParametresViewModel (découpage du
/// 2026-09-28) : changement de mot de passe (self-service) et postes
/// synchronisés. Le Journal d'audit (navigation réelle) reste dans
/// ParametresViewModel — c'est un contrat au niveau de l'écran entier
/// (<see cref="ParametresViewModel.NavigationDemandee"/>), pas propre à cet
/// onglet. Contenu déplacé tel quel — aucun comportement changé, voir
/// RAPPORT.md pour l'historique de conception.
/// </summary>
public partial class ParametresSecuriteViewModel : ViewModelBase
{
    private readonly IUtilisateurRepository _serviceUtilisateurs;
    private readonly IAppareilRepository _serviceAppareils;

    public ParametresSecuriteViewModel(IUtilisateurRepository serviceUtilisateurs, IAppareilRepository serviceAppareils)
    {
        _serviceUtilisateurs = serviceUtilisateurs;
        _serviceAppareils = serviceAppareils;

        _ = ChargerPostesSynchronisesAsync();
    }

    // ---------- Mot de passe — réel (2026-09-21) ----------
    //
    // POST /api/utilisateurs/moi/mot-de-passe (self-service, cible toujours
    // l'utilisateur connecté). Les 3 champs sont bindés comme n'importe quel
    // formulaire de ce projet (même patron que AmorcageViewModel.MotDePasseAdmin) :
    // gardés en mémoire le temps de la requête HTTPS, jamais journalisés.

    [ObservableProperty]
    public partial string MotDePasseActuel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MotDePasseActuelErreur { get; set; }

    [ObservableProperty]
    public partial string NouveauMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NouveauMotDePasseErreur { get; set; }

    [ObservableProperty]
    public partial string ConfirmationNouveauMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ConfirmationNouveauMotDePasseErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursChangementMotDePasse { get; set; }

    [ObservableProperty]
    public partial string? MessageSuccesMotDePasse { get; set; }

    [ObservableProperty]
    public partial string? ErreurMotDePasse { get; set; }

    [RelayCommand]
    private async Task ChangerMotDePasseAsync()
    {
        MotDePasseActuelErreur = string.IsNullOrEmpty(MotDePasseActuel) ? "Saisissez votre mot de passe actuel." : null;
        NouveauMotDePasseErreur = NouveauMotDePasse.Length < 12 ? "Le nouveau mot de passe doit contenir au moins 12 caractères." : null;
        ConfirmationNouveauMotDePasseErreur = ConfirmationNouveauMotDePasse != NouveauMotDePasse ? "Les mots de passe ne correspondent pas." : null;
        if (MotDePasseActuelErreur is not null || NouveauMotDePasseErreur is not null || ConfirmationNouveauMotDePasseErreur is not null) return;

        EstEnCoursChangementMotDePasse = true;
        MessageSuccesMotDePasse = null;
        ErreurMotDePasse = null;
        try
        {
            await _serviceUtilisateurs.ChangerMonMotDePasseAsync(
                new ChangerMotDePasseApiRequest(MotDePasseActuel, NouveauMotDePasse), CancellationToken.None);
            MessageSuccesMotDePasse = "Mot de passe mis à jour.";
            MotDePasseActuel = string.Empty;
            NouveauMotDePasse = string.Empty;
            ConfirmationNouveauMotDePasse = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurMotDePasse = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurMotDePasse = ex.Message;
        }
        catch (Exception ex)
        {
            ErreurMotDePasse = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursChangementMotDePasse = false;
        }
    }

    // ---------- Postes synchronisés — réel (2026-09-21) ----------
    //
    // Remplace "Appareils connectés" (2 lignes littérales, un bouton
    // "Révoquer" sans commande) : ce concept de session de connexion révocable
    // n'existe pas côté serveur. L'entité réelle la plus proche est Appareil
    // (GET/POST /api/appareils), utilisée pour la synchronisation hors-ligne
    // — moins spectaculaire qu'une "session active", mais réel : dernière
    // synchronisation de chaque poste, sans action de révocation inventée.

    public ObservableCollection<AppareilApiDto> PostesSynchronises { get; } = [];

    [ObservableProperty]
    public partial string? ErreurPostesSynchronises { get; set; }

    private async Task ChargerPostesSynchronisesAsync()
    {
        try
        {
            var appareils = await _serviceAppareils.ObtenirAppareilsAsync(CancellationToken.None);
            PostesSynchronises.Clear();
            foreach (var appareil in appareils) PostesSynchronises.Add(appareil);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurPostesSynchronises = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurPostesSynchronises = ex.Message;
        }
        catch (Exception ex)
        {
            ErreurPostesSynchronises = TraducteurErreurs.VersMessageHumain(ex);
        }
    }
}
