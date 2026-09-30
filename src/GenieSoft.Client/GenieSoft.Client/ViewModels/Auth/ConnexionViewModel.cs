using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>
/// Alimente ConnexionView (connexion.html). "Se connecter" authentifie contre l'Api
/// (<see cref="ServiceAuthentification"/>) par défaut ; en cas de succès, la session est
/// ouverte dans <see cref="SessionUtilisateur"/> et <see cref="ConnexionReussie"/> est levé —
/// c'est <see cref="GenieSoft.Client.ViewModels.MainViewModel"/> qui décide ce que cet
/// évènement signifie (même séparation des responsabilités que AppShell.NavigationDemandee :
/// cet évènement est un point d'extension, pas une navigation en soi).
///
/// Dynamisation du 2026-09-30 (RAPPORT.md §36) : le panneau établissement (nom/ville/année
/// scolaire) et la dernière synchronisation sont désormais lus en local (plus de valeurs
/// figées de la maquette) ; "Rester connecté sur ce poste" persiste réellement la session
/// (<see cref="IServiceSessionPersistante"/>) au lieu d'être une case sans effet ; le bouton
/// "Voir l'état d'erreur (démo)" a été retiré (reliquat de maquette sans place en production).
/// </summary>
public partial class ConnexionViewModel : ViewModelBase
{
    private const string TitreErreurParDefaut = "Identifiant ou mot de passe incorrect";
    private const string MessageErreurParDefaut =
        "Vérifiez la saisie ou utilisez « Mot de passe oublié ». Après 5 tentatives, l'accès est bloqué 15 minutes.";

    private readonly IServiceAuthentification _serviceAuthentification;
    private readonly IServiceAuthentification _serviceAuthLocaleDeRepli;
    private readonly IServiceRestaurationSessionLocale _restaurationSessionLocale;
    private readonly IServiceSessionPersistante _sessionPersistante;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IJournalSynchronisationRepository _serviceJournalSynchronisation;

    /// <summary>
    /// Chemin par défaut : tente <see cref="ServiceAuthentification"/> (en ligne) en premier ;
    /// si le serveur est injoignable (pas un rejet explicite d'identifiants), se replie
    /// automatiquement sur <see cref="ServiceAuthLocale"/> — voir <see cref="SeConnecter"/>.
    /// Les 3 services de contexte (établissement/année/synchro) passent par le conteneur DI
    /// comme les autres ViewModels — voir EnregistrementServices.
    /// </summary>
    public ConnexionViewModel() : this(
        new ServiceAuthentification(),
        new ServiceAuthLocale(),
        new ServiceAuthLocale(),
        new ServiceSessionPersistante(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IJournalSynchronisationRepository>())
    {
    }

    public ConnexionViewModel(
        IServiceAuthentification serviceAuthentification,
        IServiceAuthentification serviceAuthLocaleDeRepli,
        IServiceRestaurationSessionLocale restaurationSessionLocale,
        IServiceSessionPersistante sessionPersistante,
        IEtablissementRepository serviceEtablissement,
        IAnneeScolaireRepository serviceAnneesScolaires,
        IJournalSynchronisationRepository serviceJournalSynchronisation)
    {
        _serviceAuthentification = serviceAuthentification;
        _serviceAuthLocaleDeRepli = serviceAuthLocaleDeRepli;
        _restaurationSessionLocale = restaurationSessionLocale;
        _sessionPersistante = sessionPersistante;
        _serviceEtablissement = serviceEtablissement;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceJournalSynchronisation = serviceJournalSynchronisation;

        _ = ChargerContexteAsync();
        _ = TenterRestaurerSessionAsync();
    }

    /// <summary>Levé une fois la session ouverte avec succès (connexion explicite, ou
    /// restauration silencieuse d'une session persistée). Évènement .NET ordinaire, pas un
    /// ICommand — même choix que Chip.Retire (voir Controls/Chip.cs) pour la même raison :
    /// ce n'est pas une action que l'utilisateur déclenche, mais un fait que ce ViewModel
    /// signale.</summary>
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

    [ObservableProperty]
    public partial string NomEtablissement { get; set; } = "…";

    [ObservableProperty]
    public partial string LocalisationEtablissement { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteDerniereSynchronisation { get; set; } = string.Empty;

    [RelayCommand]
    private void BasculerVisibiliteMotDePasse() => MotDePasseVisible = !MotDePasseVisible;

    /// <summary>
    /// connexion.html:124-136 : masque le bandeau d'erreur, puis marque en erreur chaque
    /// champ resté vide. Si les deux champs sont remplis, appelle réellement l'Api et
    /// affiche le bandeau d'erreur (avec le message du serveur) si elle refuse la connexion.
    /// À la réussite, persiste (ou efface) la session selon <see cref="ResterConnecte"/> —
    /// jamais si l'utilisateur doit encore changer son mot de passe (voir
    /// <see cref="ContextePremiereConnexion"/> : cet état est transitoire par construction,
    /// le persister n'aurait aucun sens).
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
            try
            {
                await _serviceAuthentification.SeConnecterAsync(Identifiant, MotDePasse, CancellationToken.None);
            }
            catch (ConnexionReseauIndisponibleException)
            {
                await _serviceAuthLocaleDeRepli.SeConnecterAsync(Identifiant, MotDePasse, CancellationToken.None);
            }

            if (ResterConnecte && !SessionUtilisateur.DoitChangerMotDePasse && SessionUtilisateur.UtilisateurId is { } utilisateurId)
            {
                await _sessionPersistante.EnregistrerAsync(utilisateurId, CancellationToken.None);
            }
            else
            {
                _sessionPersistante.Effacer();
            }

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

    /// <summary>Tente de restaurer une session persistée par un lancement précédent de
    /// l'application, avant même toute interaction de l'utilisateur. Silencieux dans tous
    /// les cas sauf un compte désactivé depuis (seule information actionnable pour
    /// l'utilisateur — voir ResultatRestaurationSession).</summary>
    private async Task TenterRestaurerSessionAsync()
    {
        var utilisateurId = await _sessionPersistante.LireAsync(CancellationToken.None);
        if (utilisateurId is null) return;

        ConnexionEnCours = true;
        try
        {
            var resultat = await _restaurationSessionLocale.RestaurerAsync(utilisateurId.Value, CancellationToken.None);
            switch (resultat)
            {
                case ResultatRestaurationSession.SessionRestauree:
                    ConnexionReussie?.Invoke(this, EventArgs.Empty);
                    break;
                case ResultatRestaurationSession.CompteDesactive:
                    _sessionPersistante.Effacer();
                    ErreurTitre = "Compte désactivé";
                    ErreurMessage = "Votre compte a été désactivé. Contactez l'administrateur de votre établissement.";
                    ErreurVisible = true;
                    break;
                case ResultatRestaurationSession.SessionInvalide:
                    _sessionPersistante.Effacer();
                    break;
            }
        }
        finally
        {
            ConnexionEnCours = false;
        }
    }

    /// <summary>Panneau établissement (nom/ville/année scolaire) et dernière synchronisation —
    /// purement informatif, jamais bloquant pour la connexion elle-même : un repli discret
    /// en cas d'échec (établissement pas encore synchronisé sur un poste tout neuf, etc.),
    /// jamais un bandeau d'erreur.</summary>
    private async Task ChargerContexteAsync()
    {
        try
        {
            var etablissement = await _serviceEtablissement.ObtenirEtablissementAsync(CancellationToken.None);
            NomEtablissement = etablissement.Nom;

            var annees = await _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None);
            var aujourdHui = DateTime.Today;
            var anneeActive = annees.FirstOrDefault(a => a.DateDebut.Date <= aujourdHui && aujourdHui <= a.DateFin.Date);

            var lieu = string.Join(", ", new[] { etablissement.Ville, etablissement.Region }.Where(s => !string.IsNullOrWhiteSpace(s)));
            LocalisationEtablissement = (lieu.Length > 0, anneeActive) switch
            {
                (true, not null) => $"{lieu} · Année scolaire {anneeActive.Libelle}",
                (true, null) => lieu,
                (false, not null) => $"Année scolaire {anneeActive.Libelle}",
                (false, null) => string.Empty,
            };
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            NomEtablissement = "Établissement";
            LocalisationEtablissement = string.Empty;
        }

        try
        {
            var derniere = await _serviceJournalSynchronisation.ObtenirDerniereSynchronisationReussieAsync(CancellationToken.None);
            TexteDerniereSynchronisation = derniere is null
                ? "Aucune synchronisation effectuée."
                : $"Synchronisé le {derniere.Value.ToLocalTime():dd/MM/yyyy HH:mm}";
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            TexteDerniereSynchronisation = "—";
        }
    }
}
