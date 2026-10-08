using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Alimente ParametresView (parametres.html, 802 lignes) : le plus dense
/// écran du prototype (5 onglets, ~12 sections). Découpage en 5 classes
/// terminé le 2026-09-28 (RAPPORT.md, voir <see cref="General"/>,
/// <see cref="Academique"/>, <see cref="Frais"/>, <see cref="Securite"/>,
/// <see cref="Apparence"/>) : cette coquille ne garde que la navigation
/// (<see cref="OngletCle"/>) et le Journal d'audit (contrat de navigation
/// au niveau de l'écran entier, pas propre à un onglet).
///
/// Palette de commandes, modale "Nouvelle grille tarifaire" : HORS PÉRIMÈTRE,
/// comme sur tous les écrans précédents — décision du contrôleur, brief H1.
/// L'upload réel du logo (longtemps hors périmètre) est désormais implémenté
/// — voir <see cref="General"/>/RAPPORT.md §73.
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

    /// <summary>Onglet « Apparence » — extrait dans sa propre classe le
    /// 2026-09-28 (découpage progressif, voir RAPPORT.md).</summary>
    public ParametresApparenceViewModel Apparence { get; } = new();

    public ParametresViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementTypeEnseignementRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementCycleActifRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<ITypeFiliereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IFiliereRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<ITypeFraisRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeFraisRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IGrilleTarifaireRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeNotationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<INiveauClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<ITypeEvaluationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IUtilisateurRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAppareilRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IStatutEleveRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IStatutEnseignantRepository>())
    {
    }

    public ParametresViewModel(
        IEtablissementRepository serviceEtablissement, IEtablissementTypeEnseignementRepository serviceTypesEnseignement,
        IEtablissementCycleActifRepository serviceCyclesActifs,
        ITypeFiliereRepository serviceTypesFilieres, IFiliereRepository serviceFilieres,
        ITypeFraisRepository serviceTypesFrais, IPeriodeFraisRepository servicePeriodesFrais, IGrilleTarifaireRepository serviceGrillesTarifaires,
        IAnneeScolaireRepository serviceAnneesScolaires, IPeriodeNotationRepository servicePeriodesNotation,
        INiveauClasseRepository serviceNiveauxClasses, ITypeEvaluationRepository serviceTypesEvaluation,
        IUtilisateurRepository serviceUtilisateurs, IAppareilRepository serviceAppareils,
        IStatutEleveRepository serviceStatutsEleves, IStatutEnseignantRepository serviceStatutsEnseignants)
    {
        General = new ParametresGeneralViewModel(serviceEtablissement, serviceTypesEnseignement, serviceCyclesActifs);
        Academique = new ParametresAcademiqueViewModel(
            serviceEtablissement, serviceAnneesScolaires, servicePeriodesNotation, serviceNiveauxClasses,
            serviceTypesEvaluation, serviceTypesFilieres, serviceFilieres, serviceStatutsEleves, serviceStatutsEnseignants);
        Frais = new ParametresFraisViewModel(serviceTypesFrais, servicePeriodesFrais, serviceGrillesTarifaires, serviceNiveauxClasses);
        Securite = new ParametresSecuriteViewModel(serviceUtilisateurs, serviceAppareils);

        // "Mon profil" (badge du pied de sidebar, Controls/AppShell) pose cet
        // onglet juste avant de naviguer ici — même patron que
        // ContextePremiereConnexion.MotDePasseActuel (MainViewModel), lu une
        // seule fois puis remis à null pour ne pas s'imposer sur une
        // prochaine ouverture normale (clic sur l'item de nav "Paramètres").
        if (ContexteParametres.OngletInitial is { } ongletInitial)
        {
            OngletCle = ongletInitial;
            ContexteParametres.OngletInitial = null;
        }
    }
}
