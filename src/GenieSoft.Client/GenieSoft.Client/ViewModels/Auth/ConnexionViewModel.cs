using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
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
    private const string TitreServeurInjoignable = "Serveur injoignable";
    private const string MessageErreurParDefaut =
        "Vérifiez la saisie ou utilisez « Mot de passe oublié ». Après 5 tentatives, l'accès est bloqué 15 minutes.";

    /// <summary>Délai de tolérance hors-ligne pour un appareil déjà autorisé — voir
    /// docs/superpowers/specs/2026-10-12-licence-appareil-design.md.</summary>
    private static readonly TimeSpan DelaiToleranceHorsLigne = TimeSpan.FromDays(14);

    private readonly IServiceAuthentification _serviceAuthentification;
    private readonly IServiceAuthentification _serviceAuthLocaleDeRepli;
    private readonly IServiceRestaurationSessionLocale _restaurationSessionLocale;
    private readonly IServiceSessionPersistante _sessionPersistante;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IJournalSynchronisationRepository _serviceJournalSynchronisation;
    private readonly IServiceLicenceAppareil _serviceLicence;

    /// <summary>Ouvre un contexte local frais pour chaque vérification de licence (même
    /// granularité "un contexte par opération" que le reste du client — voir le commentaire
    /// de GenieSoftLocalDbContext.OuvrirBaseParDefaut) ; défaut en production, substitué par
    /// les tests pour pointer sur une base SQLite jetable plutôt que la vraie base locale.</summary>
    private readonly Func<GenieSoftLocalDbContext> _ouvrirContexteLocal;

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
        ConteneurApplication.Fournisseur.GetRequiredService<IJournalSynchronisationRepository>(),
        new ServiceLicenceAppareil())
    {
    }

    public ConnexionViewModel(
        IServiceAuthentification serviceAuthentification,
        IServiceAuthentification serviceAuthLocaleDeRepli,
        IServiceRestaurationSessionLocale restaurationSessionLocale,
        IServiceSessionPersistante sessionPersistante,
        IEtablissementRepository serviceEtablissement,
        IAnneeScolaireRepository serviceAnneesScolaires,
        IJournalSynchronisationRepository serviceJournalSynchronisation,
        IServiceLicenceAppareil serviceLicence,
        Func<GenieSoftLocalDbContext>? ouvrirContexteLocal = null)
    {
        _serviceAuthentification = serviceAuthentification;
        _serviceAuthLocaleDeRepli = serviceAuthLocaleDeRepli;
        _restaurationSessionLocale = restaurationSessionLocale;
        _sessionPersistante = sessionPersistante;
        _serviceEtablissement = serviceEtablissement;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceJournalSynchronisation = serviceJournalSynchronisation;
        _serviceLicence = serviceLicence;
        _ouvrirContexteLocal = ouvrirContexteLocal ?? GenieSoftLocalDbContext.OuvrirBaseParDefaut;

        _ = ChargerContexteAsync();
        _ = TenterRestaurerSessionAsync();
    }

    /// <summary>Levé une fois la session ouverte avec succès (connexion explicite, ou
    /// restauration silencieuse d'une session persistée). Évènement .NET ordinaire, pas un
    /// ICommand — même choix que Chip.Retire (voir Controls/Chip.cs) pour la même raison :
    /// ce n'est pas une action que l'utilisateur déclenche, mais un fait que ce ViewModel
    /// signale.</summary>
    public event EventHandler? ConnexionReussie;

    /// <summary>Lien « Mot de passe oublié ? » : l'écran hôte (MainViewModel) affiche l'écran de récupération.</summary>
    public event EventHandler? MotDePasseOublieDemande;

    [RelayCommand]
    private void OuvrirMotDePasseOublie() => MotDePasseOublieDemande?.Invoke(this, EventArgs.Empty);

    /// <summary>Fenêtre qui affiche les documents légaux ; remplacée par une fausse dans les tests.</summary>
    public IServiceModal Modale { get; init; } = ServiceModal.Instance;

    [RelayCommand]
    private Task LireConditionsUtilisationAsync() => Modale.OuvrirAsync(DocumentLegalViewModel.ConditionsUtilisation());

    [RelayCommand]
    private Task LirePolitiqueConfidentialiteAsync() => Modale.OuvrirAsync(DocumentLegalViewModel.PolitiqueConfidentialite());

    /// <summary>Guide d'utilisation (2026-10-28), lisible avant toute connexion : utile au premier lancement.</summary>
    [RelayCommand]
    private Task LireGuideUtilisationAsync() => Modale.OuvrirAsync(new GuideUtilisationViewModel());

    [ObservableProperty]
    public partial string Identifiant { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool MotDePasseVisible { get; set; }

    /// <summary>AUDIT Z9 : décoché par défaut ; sur un poste partagé, rester connecté doit être un choix.</summary>
    [ObservableProperty]
    public partial bool ResterConnecte { get; set; }

    [ObservableProperty]
    public partial bool ErreurVisible { get; set; }

    [ObservableProperty]
    public partial string ErreurTitre { get; set; } = TitreErreurParDefaut;

    [ObservableProperty]
    public partial string ErreurMessage { get; set; } = MessageErreurParDefaut;

    [ObservableProperty]
    public partial bool ConnexionEnCours { get; set; }

    public const string MessageAttenteServeur =
        "Connexion en cours… Si le serveur était en veille, il peut mettre jusqu'à une minute à répondre. Merci de patienter.";

    /// <summary>Délai avant d'afficher <see cref="MessageAttenteServeur"/> : une connexion normale aboutit bien avant.</summary>
    public TimeSpan DelaiAvantIndicationAttente { get; set; } = TimeSpan.FromSeconds(4);

    /// <summary>Message affiché sous le bouton quand la connexion tarde (serveur hébergé qui se réveille) ; null sinon.</summary>
    [ObservableProperty]
    public partial string? IndicationAttente { get; set; }

    private int _numeroTentative;

    private async Task SignalerAttenteLongueAsync(int tentative)
    {
        await Task.Delay(DelaiAvantIndicationAttente);
        if (ConnexionEnCours && tentative == _numeroTentative)
        {
            IndicationAttente = MessageAttenteServeur;
        }
    }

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

    /// <summary>Vrai si ce poste n'est pas autorisé à utiliser GenieSoft (licence refusée en
    /// ligne, ou hors ligne depuis plus de <see cref="DelaiToleranceHorsLigne"/> sans dernière
    /// confirmation "Autorise" connue) — lu par MainViewModel.SurConnexionReussie pour
    /// substituer l'écran de blocage au tableau de bord. Voir
    /// docs/superpowers/specs/2026-10-12-licence-appareil-design.md.</summary>
    [ObservableProperty]
    public partial bool EstAppareilBloque { get; set; }

    /// <summary>Message affiché par AppareilBloqueView quand <see cref="EstAppareilBloque"/>
    /// est vrai — jamais null dans ce cas (voir VerifierLicenceAppareilAsync), jamais de
    /// blocage sans message clair.</summary>
    [ObservableProperty]
    public partial string? MessageBlocageAppareil { get; set; }

    /// <summary>Titre affiché par AppareilBloqueView quand <see cref="EstAppareilBloque"/> est vrai : « Poste non autorisé »
    /// seulement si le serveur a refusé ce poste, « Vérification du poste impossible » si la vérification a échoué (réseau, erreur
    /// du serveur…) — voir <see cref="MotifBlocageLicence"/>. Null quand le poste n'est pas bloqué.</summary>
    [ObservableProperty]
    public partial string? TitreBlocageAppareil { get; set; }

    /// <summary>Levé depuis <see cref="SeConnecter"/> lui-même (avant toute connexion
    /// réussie) quand l'Api refuse la connexion parce que l'établissement est suspendu —
    /// voir docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md.</summary>
    public event EventHandler? EtablissementSuspendu;

    [ObservableProperty]
    public partial bool EstEtablissementSuspendu { get; set; }

    [ObservableProperty]
    public partial string? MessageSuspensionEtablissement { get; set; }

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
        _ = SignalerAttenteLongueAsync(++_numeroTentative);
        try
        {
            try
            {
                await _serviceAuthentification.SeConnecterAsync(Identifiant, MotDePasse, CancellationToken.None);
            }
            catch (ConnexionReseauIndisponibleException serveur)
            {
                try
                {
                    await _serviceAuthLocaleDeRepli.SeConnecterAsync(Identifiant, MotDePasse, CancellationToken.None);
                }
                catch (ConnexionEchoueeException horsLigne) when (horsLigne is not EtablissementSuspenduException)
                {
                    // Les deux causes, la vraie d'abord : afficher seulement le refus hors ligne (« mot de passe incorrect ») faisait
                    // croire à une erreur de saisie alors que le serveur ne répondait pas (signalé le 2026-10-24).
                    ErreurTitre = TitreServeurInjoignable;
                    ErreurMessage = $"{serveur.Message}{Environment.NewLine}{Environment.NewLine}Connexion hors ligne, avec les données de ce poste : {horsLigne.Message}";
                    ErreurVisible = true;
                    return;
                }
            }

            if (ResterConnecte && !SessionUtilisateur.DoitChangerMotDePasse && SessionUtilisateur.UtilisateurId is { } utilisateurId)
            {
                await _sessionPersistante.EnregistrerAsync(utilisateurId, CancellationToken.None);
            }
            else
            {
                _sessionPersistante.Effacer();
            }

            await VerifierLicenceAppareilAsync(CancellationToken.None);
            ConnexionReussie?.Invoke(this, EventArgs.Empty);
        }
        catch (EtablissementSuspenduException ex)
        {
            MessageSuspensionEtablissement = ex.Message;
            EstEtablissementSuspendu = true;
            EtablissementSuspendu?.Invoke(this, EventArgs.Empty);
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
            IndicationAttente = null;
        }
    }

    /// <summary>Tente de restaurer une session persistée par un lancement précédent de
    /// l'application, avant même toute interaction de l'utilisateur. Silencieux dans tous
    /// les cas sauf un compte désactivé depuis (seule information actionnable pour
    /// l'utilisateur — voir ResultatRestaurationSession).
    ///
    /// Lancée en tâche de fond (jamais attendue) depuis le constructeur : si une connexion
    /// explicite via <see cref="SeConnecter"/> réussit entre-temps (l'utilisateur a été plus
    /// rapide que cette restauration silencieuse — d'autant plus probable depuis la Tâche 10,
    /// qui ajoute un aller-retour réseau/disque à SeConnecter via VerifierLicenceAppareilAsync),
    /// <see cref="SessionUtilisateur.EstConnecte"/> devient vrai pendant l'attente de
    /// <see cref="_sessionPersistante.LireAsync"/> ci-dessous : il n'y a alors plus rien à
    /// restaurer, et agir quand même sur un résultat obsolète effacerait à tort (voir
    /// ResultatRestaurationSession.SessionInvalide ci-dessous) la session que SeConnecter vient
    /// juste de persister. D'où la vérification immédiatement après l'attente, avant tout usage
    /// du résultat.</summary>
    private async Task TenterRestaurerSessionAsync()
    {
        var utilisateurId = await _sessionPersistante.LireAsync(CancellationToken.None);
        if (utilisateurId is null || SessionUtilisateur.EstConnecte) return;

        ConnexionEnCours = true;
        try
        {
            var resultat = await _restaurationSessionLocale.RestaurerAsync(utilisateurId.Value, CancellationToken.None);
            switch (resultat)
            {
                case ResultatRestaurationSession.SessionRestauree:
                    await VerifierLicenceAppareilAsync(CancellationToken.None);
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
        var panneau = await PanneauEtablissementAcces.ChargerAsync(_serviceEtablissement, _serviceAnneesScolaires, _serviceJournalSynchronisation, CancellationToken.None);
        NomEtablissement = panneau.NomEtablissement;
        LocalisationEtablissement = panneau.LocalisationEtablissement;
        TexteDerniereSynchronisation = panneau.TexteDerniereSynchronisation;
    }

    /// <summary>Appelée juste avant chaque levée de <see cref="ConnexionReussie"/> (connexion
    /// en ligne réussie, ou restauration d'une session en cache) : décide si ce poste est
    /// autorisé à utiliser GenieSoft. Chemin en ligne : enregistre le contact de l'appareil et
    /// lit son statut en un seul appel
    /// (<see cref="IServiceLicenceAppareil.EnregistrerContactEtObtenirStatutAsync"/>) — ce même
    /// appel auto-enregistre un appareil encore inconnu du serveur, au lieu de supposer qu'il
    /// existe déjà, et met à jour le cache local (<see cref="StockageLicence"/>) avec le statut
    /// confirmé. Chemin hors ligne (Api injoignable, ou toute autre erreur inattendue) : se
    /// replie sur la dernière confirmation "Autorise" connue, tolérée pendant
    /// <see cref="DelaiToleranceHorsLigne"/> — passé ce délai (ou si aucune confirmation n'a
    /// jamais été obtenue), le poste est bloqué. Le titre et le message du blocage disent la
    /// VRAIE cause (<see cref="MotifBlocageLicence"/> : refus, réseau, erreur du serveur avec son
    /// code…), sans jamais changer qui est bloqué. Voir
    /// docs/superpowers/specs/2026-10-12-licence-appareil-design.md.</summary>
    private async Task VerifierLicenceAppareilAsync(CancellationToken ct)
    {
        var appareilId = GestionnaireAppareil.ObtenirOuGenererId(DossierDonneesLocal.Resoudre());
        var maintenant = DateTime.UtcNow;

        await using var contexte = _ouvrirContexteLocal();

        try
        {
            var statut = await _serviceLicence.EnregistrerContactEtObtenirStatutAsync(
                appareilId, Environment.MachineName, "Desktop", GestionnaireEmpreinteMaterielle.Calculer(), ct);
            await StockageLicence.EcrireAsync(contexte, statut.Statut.ToString(), maintenant, ct);
            var refus = statut.EstBloque ? MotifBlocageLicence.Refuse() : null;
            EstAppareilBloque = statut.EstBloque;
            TitreBlocageAppareil = refus?.Titre;
            MessageBlocageAppareil = refus?.Message;
        }
        catch (Exception e)
        {
            // Vérification impossible : réseau coupé, serveur lent ou en erreur (500, 503…), session non reconnue, ou erreur
            // inattendue (désérialisation, SQLite…). Dans tous les cas on ne laisse jamais une connexion planter sur un appel qui
            // n'est qu'une vérification de poste (Important #2 de la revue finale du 2026-10-13) : on se replie sur la dernière
            // confirmation connue. Qui est bloqué ne dépend PAS de la cause ; seul le MESSAGE en dépend (RAPPORT.md §98) —
            // auparavant, une erreur 500 du serveur s'affichait comme une coupure d'internet.
            System.Diagnostics.Debug.WriteLine(
                $"VerifierLicenceAppareilAsync : vérification impossible ({e.GetType().Name}, code {(e as AppelApiEchoueException)?.CodeHttp?.ToString() ?? "aucun"}), repli sur la dernière confirmation. {e.Message}");

            var (statutConnu, derniereConfirmation) = await StockageLicence.LireAsync(contexte, ct);
            var toujoursValide = statutConnu == "Autorise" && derniereConfirmation is { } date && maintenant - date < DelaiToleranceHorsLigne;
            var motif = toujoursValide ? null : MotifBlocageLicence.Depuis(e);

            EstAppareilBloque = !toujoursValide;
            TitreBlocageAppareil = motif?.Titre;
            MessageBlocageAppareil = motif?.Message;
        }
    }
}
