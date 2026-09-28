using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Alimente ParametresView (parametres.html, 802 lignes) : le plus dense
/// écran du prototype (5 onglets, ~12 sections). Découpage en cours depuis
/// le 2026-09-28 (RAPPORT.md) — chaque onglet devient progressivement une
/// classe séparée (voir <see cref="General"/>, premier onglet extrait) ;
/// cette classe garde la navigation (<see cref="OngletCle"/>) et, tant
/// qu'ils n'ont pas été extraits à leur tour, le contenu des onglets
/// Académique, Frais de scolarité, Compte et sécurité, Apparence.
///
/// Palette de commandes, modale "Nouvelle grille tarifaire", upload réel du
/// logo, vrai changement de thème (Application.Current.RequestedThemeVariant)
/// et toute navigation réelle : HORS PÉRIMÈTRE, comme sur tous les écrans
/// précédents — décision du contrôleur, brief H1.
/// </summary>
public partial class ParametresViewModel : ViewModelBase, IDemandeNavigation
{
    // ---------- Navigation verticale des paramètres ----------
    //
    // Réorganisée le 2026-09-21 (recommandation UX/UI validée) : les 5
    // onglets se répartissent en 2 groupes visuellement séparés — les
    // réglages d'ÉTABLISSEMENT (Identité, Académique, Frais de scolarité,
    // partagés par tout le monde) et ceux de CE POSTE (Compte et sécurité,
    // Apparence, propres à cette machine/cet utilisateur). OngletCle
    // (string) remplace l'ancien index entier : chaque item de nav est
    // désormais un bouton (SelectionnerOngletCommand) plutôt qu'un
    // ListBoxItem, ce qui permet d'intercaler librement des en-têtes de
    // groupe sans décaler d'index. Les 5 propriétés OngletEst* ci-dessous
    // gardent leur nom (pilotent déjà l'IsVisible des 5 panneaux) pour ne
    // rien casser côté vue.

    [ObservableProperty]
    public partial string OngletCle { get; set; } = "general";

    public bool OngletEstGeneral => OngletCle == "general";
    public bool OngletEstAcademique => OngletCle == "academique";
    public bool OngletEstFrais => OngletCle == "frais";
    public bool OngletEstSecurite => OngletCle == "securite";
    public bool OngletEstApparence => OngletCle == "apparence";

    partial void OnOngletCleChanged(string value)
    {
        OnPropertyChanged(nameof(OngletEstGeneral));
        OnPropertyChanged(nameof(OngletEstAcademique));
        OnPropertyChanged(nameof(OngletEstFrais));
        OnPropertyChanged(nameof(OngletEstSecurite));
        OnPropertyChanged(nameof(OngletEstApparence));
    }

    [RelayCommand]
    private void SelectionnerOnglet(string cle) => OngletCle = cle;

    /// <summary>Onglet « Général » — extrait dans sa propre classe le
    /// 2026-09-28 (découpage progressif, voir RAPPORT.md). Construit dans le
    /// constructeur ci-dessous avec les mêmes services (partagés avec les
    /// paramètres académiques pour <c>IEtablissementRepository</c>).</summary>
    public ParametresGeneralViewModel General { get; }

    /// <summary>Onglet « Académique » — extrait dans sa propre classe le
    /// 2026-09-28 (découpage progressif, voir RAPPORT.md).</summary>
    public ParametresAcademiqueViewModel Academique { get; }

    // =====================================================================
    // Onglet « Frais de scolarité » (parametres.html:284-349).
    // =====================================================================
    //
    // Grille réelle (GET/POST /api/grilles-tarifaires) : montant par défaut
    // pour une combinaison type de frais × période × secteur × type
    // d'enseignement. GrillesTarifaires reste une collection de projections
    // d'affichage (GrilleTarifaireLigne) pour ne pas modifier le DataTemplate
    // existant ; AjouterGrilleTarifaireAsync reconstruit la ligne après coup.
    public ObservableCollection<GrilleTarifaireLigne> GrillesTarifaires { get; } = [];

    public ObservableCollection<TypeFraisApiDto> TypesFraisDisponibles { get; } = [];
    public ObservableCollection<PeriodeFraisApiDto> PeriodesFraisDisponibles { get; } = [];

    [ObservableProperty]
    public partial TypeFraisApiDto? TypeFraisSelectionne { get; set; }

    [ObservableProperty]
    public partial PeriodeFraisApiDto? PeriodeFraisSelectionnee { get; set; }

    [ObservableProperty]
    public partial bool NouvelleGrilleSecteurEstPublic { get; set; } = true;

    [ObservableProperty]
    public partial bool NouvelleGrilleTypeEstGeneral { get; set; } = true;

    [ObservableProperty]
    public partial decimal? NouvelleGrilleMontant { get; set; }

    [ObservableProperty]
    public partial string? ErreurGrilleTarifaire { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutGrilleTarifaire { get; set; }

    [RelayCommand]
    private void DefinirNouvelleGrilleSecteurPublic() => NouvelleGrilleSecteurEstPublic = true;

    [RelayCommand]
    private void DefinirNouvelleGrilleSecteurPrive() => NouvelleGrilleSecteurEstPublic = false;

    [RelayCommand]
    private void DefinirNouvelleGrilleTypeGeneral() => NouvelleGrilleTypeEstGeneral = true;

    [RelayCommand]
    private void DefinirNouvelleGrilleTypeProfessionnel() => NouvelleGrilleTypeEstGeneral = false;

    private async Task ChargerGrillesTarifairesAsync()
    {
        try
        {
            TypesFraisDisponibles.Clear();
            foreach (var type in await _serviceTypesFrais.ObtenirTypesFraisAsync(CancellationToken.None)) TypesFraisDisponibles.Add(type);
            TypeFraisSelectionne = TypesFraisDisponibles.FirstOrDefault();

            PeriodesFraisDisponibles.Clear();
            foreach (var periode in await _servicePeriodesFrais.ObtenirPeriodesFraisAsync(CancellationToken.None)) PeriodesFraisDisponibles.Add(periode);
            PeriodeFraisSelectionnee = PeriodesFraisDisponibles.FirstOrDefault();

            GrillesTarifaires.Clear();
            foreach (var grille in await _serviceGrillesTarifaires.ObtenirGrillesTarifairesAsync(CancellationToken.None))
                GrillesTarifaires.Add(ProjeterGrilleTarifaire(grille));
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurGrilleTarifaire = ex.Message;
        }
    }

    private static GrilleTarifaireLigne ProjeterGrilleTarifaire(GrilleTarifaireApiDto grille) => new(
        grille.Id,
        $"{grille.TypeFraisNom} — {grille.PeriodeFraisLibelle}",
        grille.Secteur == SecteurApi.Public ? "Public" : "Privé",
        [grille.TypeEnseignement == TypeEnseignementApi.General ? "Général" : "Professionnel"],
        $"{grille.Montant:N0} FCFA".Replace(",", " "),
        grille.Montant);

    [RelayCommand]
    private async Task AjouterGrilleTarifaireAsync()
    {
        ErreurGrilleTarifaire = TypeFraisSelectionne is null ? "Sélectionnez un type de frais."
            : PeriodeFraisSelectionnee is null ? "Sélectionnez une période."
            : NouvelleGrilleMontant is null or <= 0 ? "Le montant doit être strictement positif."
            : null;
        if (ErreurGrilleTarifaire is not null) return;

        EstEnCoursAjoutGrilleTarifaire = true;
        try
        {
            var secteur = NouvelleGrilleSecteurEstPublic ? SecteurApi.Public : SecteurApi.Prive;
            var type = NouvelleGrilleTypeEstGeneral ? TypeEnseignementApi.General : TypeEnseignementApi.Professionnel;
            var montant = NouvelleGrilleMontant!.Value;

            var id = await _serviceGrillesTarifaires.CreerGrilleTarifaireAsync(
                new CreerGrilleTarifaireApiRequest(TypeFraisSelectionne!.Id, PeriodeFraisSelectionnee!.Id, secteur, type, montant),
                CancellationToken.None);

            GrillesTarifaires.Add(ProjeterGrilleTarifaire(new GrilleTarifaireApiDto(
                id, TypeFraisSelectionne.Id, TypeFraisSelectionne.Nom, PeriodeFraisSelectionnee!.Id, PeriodeFraisSelectionnee.Libelle,
                secteur, type, montant)));
            NouvelleGrilleMontant = null;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurGrilleTarifaire = ex.Message;
        }
        finally
        {
            EstEnCoursAjoutGrilleTarifaire = false;
        }
    }

    /// <summary>"Modifier" (menu "…" de chaque grille) : ouvre la modale de
    /// changement de montant et recharge la liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierGrilleTarifaireAsync(GrilleTarifaireLigne grille)
    {
        var vm = new ModifierGrilleTarifaireViewModel(grille, _serviceGrillesTarifaires);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerGrillesTarifairesAsync();
        }
    }

    /// <summary>"Archiver" (menu "…" de chaque grille) : supprime
    /// logiquement la grille (DELETE /api/grilles-tarifaires/{id}), avec confirmation.</summary>
    [RelayCommand]
    private async Task ArchiverGrilleTarifaireAsync(GrilleTarifaireLigne grille)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette grille tarifaire ?",
            $"{grille.Nom} sera archivée et ne sera plus visible dans la liste.",
            ct => _serviceGrillesTarifaires.ArchiverGrilleTarifaireAsync(grille.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            await ChargerGrillesTarifairesAsync();
        }
    }

    // =====================================================================
    // Onglet « Compte et sécurité » (renommé le 2026-09-21, ex-« Sécurité »).
    // =====================================================================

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
    public partial string? MessageMotDePasse { get; set; }

    [RelayCommand]
    private async Task ChangerMotDePasseAsync()
    {
        MotDePasseActuelErreur = string.IsNullOrEmpty(MotDePasseActuel) ? "Saisissez votre mot de passe actuel." : null;
        NouveauMotDePasseErreur = NouveauMotDePasse.Length < 12 ? "Le nouveau mot de passe doit contenir au moins 12 caractères." : null;
        ConfirmationNouveauMotDePasseErreur = ConfirmationNouveauMotDePasse != NouveauMotDePasse ? "Les mots de passe ne correspondent pas." : null;
        if (MotDePasseActuelErreur is not null || NouveauMotDePasseErreur is not null || ConfirmationNouveauMotDePasseErreur is not null) return;

        EstEnCoursChangementMotDePasse = true;
        MessageMotDePasse = null;
        try
        {
            await _serviceUtilisateurs.ChangerMonMotDePasseAsync(
                new ChangerMotDePasseApiRequest(MotDePasseActuel, NouveauMotDePasse), CancellationToken.None);
            MessageMotDePasse = "Mot de passe mis à jour.";
            MotDePasseActuel = string.Empty;
            NouveauMotDePasse = string.Empty;
            ConfirmationNouveauMotDePasse = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            MessageMotDePasse = ex.Message;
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
    }

    // ---------- Journal d'audit — navigation réelle (2026-09-21) ----------

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void VoirJournalAudit() => NavigationDemandee?.Invoke(this, "journal-audit");

    // =====================================================================
    // Onglet « Apparence ».
    // =====================================================================

    /// <summary>Sélecteur de thème — réellement fonctionnel depuis le
    /// 2026-09-21 (recommandation UX/UI validée) : applique
    /// Application.Current.RequestedThemeVariant ET persiste le choix dans
    /// "preferences.json" (voir PreferencesLocales/App.axaml.cs), pour que le
    /// thème choisi survive au redémarrage — contrairement à
    /// client.settings.json (ConfigurationClient), qui porte des réglages
    /// "fixés une fois à l'installation", pas une préférence modifiable
    /// librement comme celle-ci.</summary>
    [ObservableProperty]
    public partial string ThemeSelectionne { get; set; } = PreferencesLocales.Charger().Theme;

    public bool ThemeEstClair => ThemeSelectionne == "light";
    public bool ThemeEstSombre => ThemeSelectionne == "dark";
    public bool ThemeEstSysteme => ThemeSelectionne == "system";

    partial void OnThemeSelectionneChanged(string value)
    {
        OnPropertyChanged(nameof(ThemeEstClair));
        OnPropertyChanged(nameof(ThemeEstSombre));
        OnPropertyChanged(nameof(ThemeEstSysteme));

        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = value switch
            {
                "light" => ThemeVariant.Light,
                "dark" => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
        }

        new PreferencesLocales(value).Enregistrer();
    }

    [RelayCommand]
    private void SelectionnerThemeClair() => ThemeSelectionne = "light";

    [RelayCommand]
    private void SelectionnerThemeSombre() => ThemeSelectionne = "dark";

    [RelayCommand]
    private void SelectionnerThemeSysteme() => ThemeSelectionne = "system";

    private readonly ITypeFraisRepository _serviceTypesFrais;
    private readonly IPeriodeFraisRepository _servicePeriodesFrais;
    private readonly IGrilleTarifaireRepository _serviceGrillesTarifaires;
    private readonly IUtilisateurRepository _serviceUtilisateurs;
    private readonly IAppareilRepository _serviceAppareils;

    public ParametresViewModel()
        : this(
            new ServiceEtablissementLocal(), new ServiceEtablissementTypesEnseignementLocal(), new ServiceTypesFilieresLocal(), new ServiceFilieresLocal(),
            new ServiceTypesFraisLocal(), new ServicePeriodesFraisLocal(), new ServiceGrillesTarifairesLocal(), new ServiceAnneesScolairesLocal(),
            new ServicePeriodesNotationLocal(), new ServiceNiveauxClassesLocal(), new ServiceTypesEvaluationLocal(), new ServiceUtilisateursLocal(),
            new ServiceAppareilsLocal())
    {
    }

    public ParametresViewModel(
        IEtablissementRepository serviceEtablissement, IEtablissementTypeEnseignementRepository serviceTypesEnseignement,
        ITypeFiliereRepository serviceTypesFilieres, IFiliereRepository serviceFilieres,
        ITypeFraisRepository serviceTypesFrais, IPeriodeFraisRepository servicePeriodesFrais, IGrilleTarifaireRepository serviceGrillesTarifaires,
        IAnneeScolaireRepository serviceAnneesScolaires, IPeriodeNotationRepository servicePeriodesNotation,
        INiveauClasseRepository serviceNiveauxClasses, ITypeEvaluationRepository serviceTypesEvaluation,
        IUtilisateurRepository serviceUtilisateurs, IAppareilRepository serviceAppareils)
    {
        General = new ParametresGeneralViewModel(serviceEtablissement, serviceTypesEnseignement);
        Academique = new ParametresAcademiqueViewModel(
            serviceEtablissement, serviceAnneesScolaires, servicePeriodesNotation, serviceNiveauxClasses,
            serviceTypesEvaluation, serviceTypesFilieres, serviceFilieres);
        _serviceTypesFrais = serviceTypesFrais;
        _servicePeriodesFrais = servicePeriodesFrais;
        _serviceGrillesTarifaires = serviceGrillesTarifaires;
        _serviceUtilisateurs = serviceUtilisateurs;
        _serviceAppareils = serviceAppareils;

        _ = ChargerPostesSynchronisesAsync();
        _ = ChargerGrillesTarifairesAsync();
    }
}
