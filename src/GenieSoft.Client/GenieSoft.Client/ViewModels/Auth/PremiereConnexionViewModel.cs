using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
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
        // Panneau de gauche réel (il affichait un établissement de démonstration en dur) — seulement dans l'application, les tests
        // construisant ce ViewModel sans conteneur.
        _ = ChargerPanneauAsync(
            ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IJournalSynchronisationRepository>());
    }

    [ObservableProperty]
    public partial string NomEtablissement { get; set; } = "…";

    [ObservableProperty]
    public partial string LocalisationEtablissement { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteDerniereSynchronisation { get; set; } = string.Empty;

    private async System.Threading.Tasks.Task ChargerPanneauAsync(
        IEtablissementRepository etablissements, IAnneeScolaireRepository annees, IJournalSynchronisationRepository journal)
    {
        var panneau = await PanneauEtablissementAcces.ChargerAsync(etablissements, annees, journal, System.Threading.CancellationToken.None);
        NomEtablissement = panneau.NomEtablissement;
        LocalisationEtablissement = panneau.LocalisationEtablissement;
        TexteDerniereSynchronisation = panneau.TexteDerniereSynchronisation;
    }

    public PremiereConnexionViewModel(IUtilisateurRepository serviceUtilisateurs)
    {
        _serviceUtilisateurs = serviceUtilisateurs;
        _motDePasseActuel = ContextePremiereConnexion.MotDePasseActuel ?? string.Empty;
        ContextePremiereConnexion.MotDePasseActuel = null;
        AvertissementSupport = SessionUtilisateur.ReinitialiseParSupportLe is { } le
            ? $"Votre mot de passe a été réinitialisé par le support GénieSchool le {le.ToLocalTime():dd/MM/yyyy à HH:mm}. "
              + "Si vous n'êtes pas à l'origine de cette demande, prévenez immédiatement le support et la direction de l'établissement."
            : null;
    }

    /// <summary>Levé une fois le mot de passe changé avec succès côté
    /// serveur. Évènement .NET ordinaire, pas un ICommand — même choix que
    /// ConnexionViewModel.ConnexionReussie.</summary>
    public event EventHandler? MotDePasseDefini;

    /// <summary>Annonce d'une réinitialisation par le support GénieSchool (récupération assistée) : aucune intervention ne passe inaperçue.</summary>
    public string? AvertissementSupport { get; }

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
        // Règle partagée (RAPPORT.md §102, lot 1A) : l'écran n'exigeait que « non vide » et « identique » — un mot de passe d'un caractère passait. Le mot de passe
        // temporaire est connu ici (il vient de la connexion) : le refuser comme nouveau mot de passe évite un aller-retour inutile ; le service local vérifie en plus
        // l'identifiant. La confirmation n'est jugée que si le nouveau mot de passe est bon : deux messages en même temps noieraient le premier.
        NouveauMotDePasseErreur = ReglesMotDePasse.Valider(NouveauMotDePasse, _motDePasseActuel).Erreur(ReglesMotDePasse.ChampNouveau);
        ConfirmerMotDePasseErreur = NouveauMotDePasseErreur is null ? ReglesMotDePasse.ErreurConfirmation(NouveauMotDePasse, ConfirmerMotDePasse) : null;
        ErreurServeur = null;

        if (NouveauMotDePasseErreur is not null || ConfirmerMotDePasseErreur is not null) return;

        EstEnCours = true;
        try
        {
            await _serviceUtilisateurs.ChangerMonMotDePasseAsync(
                new ChangerMotDePasseApiRequest(_motDePasseActuel, NouveauMotDePasse), CancellationToken.None);
            MotDePasseDefini?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException)
        {
            ErreurServeur = ex.Message;
        }
        catch (Exception ex)
        {
            // Aucune exception ne doit sortir d'une commande asynchrone (elle planterait le processus) ni atteindre l'écran sous sa forme technique.
            ErreurServeur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }
}
