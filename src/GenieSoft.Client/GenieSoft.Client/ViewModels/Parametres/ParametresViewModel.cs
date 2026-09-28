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

    /// <summary>Onglet « Frais de scolarité » — extrait dans sa propre
    /// classe le 2026-09-28 (découpage progressif, voir RAPPORT.md).</summary>
    public ParametresFraisViewModel Frais { get; }

    /// <summary>Onglet « Compte et sécurité » — extrait dans sa propre
    /// classe le 2026-09-28 (découpage progressif, voir RAPPORT.md). Le
    /// Journal d'audit (juste en dessous) reste ici : navigation réelle au
    /// niveau de l'écran entier, pas propre à cet onglet.</summary>
    public ParametresSecuriteViewModel Securite { get; }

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
        Frais = new ParametresFraisViewModel(serviceTypesFrais, servicePeriodesFrais, serviceGrillesTarifaires);
        Securite = new ParametresSecuriteViewModel(serviceUtilisateurs, serviceAppareils);
    }
}
