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
public partial class ParametresViewModel : ViewModelBase, IDemandeNavigation, IChangementsNonEnregistres
{
    // ---------- Navigation verticale des paramètres ----------
    //
    // Réorganisée le 2026-09-21 (recommandation UX/UI validée) : les 5
    // onglets se répartissent en 2 groupes visuellement séparés — les
    // réglages d'ÉTABLISSEMENT (Identité, Académique, Frais de scolarité,
    // partagés par tout le monde) et « Mon espace » (Compte et sécurité,
    // Apparence ; ex-groupe « Ce poste » : le mot de passe vaut pour le compte sur tous
    // les postes, RAPPORT.md §102). OngletCle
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

    /// <summary>Paramètres › Carte scolaire (§230) : couleur, filigrane et aperçu ; mêmes droits et même enregistrement que l'Identité.</summary>
    /// Depuis le 2026-12-21, c'est le sous-onglet Académique › Carte scolaire, entre Types d'évaluation et Bulletins.
    public bool OngletEstCarte => OngletEstAcademique && Academique.SectionEstCarte;

    // Visibilité des onglets de la nav : un onglet est visible si le rôle connecté a AU MOINS UNE
    // des permissions listées (GardeDroits.AutoriseUnDe, inchangé hors session). Le code unique
    // retenu pour « Académique » et « Sécurité » n'est pas un choix de confort : la permission
    // secondaire de chacun est aussi accordée à un autre rôle dans RolePermissionConfiguration.cs
    // (PeriodeNotationConsulter → Enseignant ; AppareilConsulter → tous les rôles, via le socle de synchro),
    // ce qui afficherait l'onglet à des rôles qui ne doivent pas le voir.
    public bool OngletVisibleGeneral => GardeDroits.AutoriseUnDe(CodesPermission.EtablissementConsulter);
    public bool OngletVisibleAcademique => GardeDroits.AutoriseUnDe(CodesPermission.AnneeScolaireConsulter);
    public bool OngletVisibleFrais => GardeDroits.AutoriseUnDe(CodesPermission.TypeFraisConsulter, CodesPermission.PeriodeFraisConsulter, CodesPermission.GrilleTarifaireConsulter);
    public bool OngletVisibleSecurite => GardeDroits.AutoriseUnDe(CodesPermission.JournalAuditConsulter);
    public bool OngletVisibleApparence => true;
    public bool OngletVisibleCarte => OngletVisibleGeneral;

    /// <summary>Premier onglet visible dans l'ordre de la nav — repli quand l'onglet par défaut
    /// (« general ») ou celui posé par ContexteParametres n'est pas visible pour le rôle connecté.
    /// « Apparence » est toujours visible : ce repli ne renvoie donc jamais une clé d'onglet cachée.</summary>
    private string PremierOngletVisible() => OngletVisibleGeneral ? "general"
        : OngletVisibleAcademique ? "academique"
        : OngletVisibleFrais ? "frais"
        : OngletVisibleSecurite ? "securite"
        : "apparence";

    private bool OngletEstVisible(string cle) => cle switch
    {
        "general" or "carte" => OngletVisibleGeneral,
        "academique" => OngletVisibleAcademique,
        "frais" => OngletVisibleFrais,
        "securite" => OngletVisibleSecurite,
        _ => true,
    };

    partial void OnOngletCleChanged(string value)
    {
        OnPropertyChanged(nameof(OngletEstGeneral));
        OnPropertyChanged(nameof(OngletEstAcademique));
        OnPropertyChanged(nameof(OngletEstFrais));
        OnPropertyChanged(nameof(OngletEstSecurite));
        OnPropertyChanged(nameof(OngletEstApparence));
        OnPropertyChanged(nameof(OngletEstCarte));
        OnPropertyChanged(nameof(BarreIdentiteVisible));
        OnPropertyChanged(nameof(BarreReglesVisible));
    }

    // ---------- Sous-titre, mise en page compacte, modifications non enregistrées (RAPPORT.md §93) ----------

    /// <summary>Sous-titre de la page : le VRAI nom de l'établissement enregistré (il était codé en dur
    /// « Complexe Scolaire Le Sahel » pour tous les établissements — §93, F8).</summary>
    public string SousTitre => General.NomEtablissementEnregistre is { Length: > 0 } nom
        ? $"{nom} · les réglages ci-dessous s'appliquent à tout l'établissement, sauf indication contraire."
        : "Les réglages ci-dessous s'appliquent à tout l'établissement, sauf indication contraire.";

    /// <summary>Vrai sur un écran étroit : la navigation latérale fixe (220 px) laisse alors trop peu de place au
    /// contenu, elle devient une barre horizontale au-dessus. Posé par le code-behind de la vue d'après sa largeur réelle.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstLarge))]
    public partial bool EstCompact { get; set; }

    public bool EstLarge => !EstCompact;

    partial void OnEstCompactChanged(bool value)
    {
        Academique.EstCompact = value;
        Frais.EstCompact = value;
        Securite.EstCompact = value;
    }

    /// <summary>La barre d'enregistrement n'apparaît que sur les onglets Identité et Carte scolaire (un seul formulaire, §230) : quand des modifications
    /// attendent d'être enregistrées, puis — après un enregistrement réussi — le temps d'afficher la confirmation, jusqu'à la saisie suivante.</summary>
    public bool BarreIdentiteVisible => (OngletEstGeneral || OngletEstCarte)
        && (General.AChangementsNonEnregistres || General.MessageSuccesIdentite is not null || General.MessageErreurIdentite is not null);

    /// <summary>Barre d'enregistrement de la section « Règles » de l'onglet Académique : mêmes conditions que celle de l'Identité
    /// (modifications en attente, puis le temps d'afficher le résultat de l'enregistrement).</summary>
    public bool BarreReglesVisible => OngletEstAcademique && Academique.SectionEstRegles
        && (Academique.Regles.AChangementsNonEnregistres || Academique.Regles.MessageSucces is not null || Academique.Regles.MessageErreur is not null);

    /// <inheritdoc />
    public bool ADesChangementsNonEnregistres => General.AChangementsNonEnregistres || Academique.Regles.AChangementsNonEnregistres;

    /// <inheritdoc />
    public string MessageAvantDeQuitter => General.AChangementsNonEnregistres && Academique.Regles.AChangementsNonEnregistres
        ? "Vous avez modifié les informations de l'établissement et les règles académiques sans les enregistrer. Si vous quittez maintenant, ces modifications seront perdues."
        : Academique.Regles.AChangementsNonEnregistres
            ? "Vous avez modifié les règles académiques sans les enregistrer. Si vous quittez maintenant, ces modifications seront perdues."
            : "Vous avez modifié les informations de l'établissement sans les enregistrer. Si vous quittez maintenant, ces modifications seront perdues.";

    private void SurChangementRegles(object? expediteur, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ReglesAcademiquesViewModel.MessageSucces) or nameof(ReglesAcademiquesViewModel.MessageErreur))
        {
            OnPropertyChanged(nameof(BarreReglesVisible));
        }
        else if (e.PropertyName == nameof(ReglesAcademiquesViewModel.AChangementsNonEnregistres))
        {
            OnPropertyChanged(nameof(BarreReglesVisible));
            OnPropertyChanged(nameof(ADesChangementsNonEnregistres));
            OnPropertyChanged(nameof(MessageAvantDeQuitter));
        }
    }

    private void SurChangementAcademique(object? expediteur, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ParametresAcademiqueViewModel.SectionCle))
        {
            OnPropertyChanged(nameof(BarreReglesVisible));
            OnPropertyChanged(nameof(OngletEstCarte));
            OnPropertyChanged(nameof(BarreIdentiteVisible));
        }
    }

    private void SurChangementGeneral(object? expediteur, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ParametresGeneralViewModel.NomEtablissementEnregistre))
        {
            OnPropertyChanged(nameof(SousTitre));
        }
        else if (e.PropertyName is nameof(ParametresGeneralViewModel.MessageSuccesIdentite) or nameof(ParametresGeneralViewModel.MessageErreurIdentite))
        {
            OnPropertyChanged(nameof(BarreIdentiteVisible));
        }
        else if (e.PropertyName == nameof(ParametresGeneralViewModel.AChangementsNonEnregistres))
        {
            OnPropertyChanged(nameof(BarreIdentiteVisible));
            OnPropertyChanged(nameof(ADesChangementsNonEnregistres));
            OnPropertyChanged(nameof(MessageAvantDeQuitter));
        }
    }

    [RelayCommand]
    private void SelectionnerOnglet(string cle)
    {
        // Garde-fou défense-en-profondeur (2026-10-17, sous-projet 1 du masquage d'écrans
        // sensibles) : un bouton caché ne devrait jamais être cliqué, mais cette vérification
        // bloque aussi toute sélection programmatique (CommandParameter contourné, test, etc.)
        // d'un onglet que le rôle connecté n'a pas le droit de consulter.
        if (!OngletEstVisible(cle))
        {
            return;
        }

        // « carte » n'est plus un onglet principal (2026-12-21) : il ouvre Académique › Carte scolaire.
        if (cle == "carte")
        {
            Academique.SectionCle = "carte";
            cle = "academique";
        }

        if (!OngletEstVisible(cle))
        {
            return;
        }

        // Compte et sécurité (RAPPORT.md §102) : le formulaire de mot de passe est vidé en quittant l'onglet (un mot de passe ne reste pas en mémoire plus longtemps que nécessaire).
        if (OngletEstSecurite && cle != "securite")
        {
            Securite.MotDePasse.Reinitialiser();
        }

        OngletCle = cle;

        // Compte, postes et aperçu du journal sont relus à chaque entrée (ils ne l'étaient qu'une fois, à l'ouverture de l'écran).
        if (cle == "securite")
        {
            _ = Securite.ActualiserAsync();
        }



        // Frais de scolarité (RAPPORT.md §100, Phase 1) : relu à chaque entrée dans l'onglet, pour que les niveaux, types et périodes créés ailleurs
        // dans Paramètres y apparaissent sans rouvrir l'écran (les listes n'étaient lues qu'une fois).
        if (cle == "frais")
        {
            _ = Frais.ActualiserAsync();
        }
    }

    /// <summary>Onglet « Général » — extrait dans sa propre classe le
    /// 2026-09-28 (découpage progressif, voir RAPPORT.md). Construit dans le
    /// constructeur ci-dessous avec les mêmes services (partagés avec les
    /// paramètres académiques pour <c>IEtablissementRepository</c>).</summary>
    public ParametresGeneralViewModel General { get; }

    /// <summary>Carte « Décisions définitives » de l'onglet Identité (numéro d'agrément, cycles, types d'enseignement) —
    /// extraite de <see cref="General"/> le 2026-10-14 (RAPPORT.md §93).</summary>
    public ParametresStructureViewModel Structure { get; }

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

    /// <summary>Onglet « Identité », carte « Signature et cachet » (RAPPORT.md §127.5, lot 4).</summary>
    public ParametresSignatureViewModel Signature { get; }

    public ParametresViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementTypeEnseignementRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementCycleActifRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<ITypeFiliereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IFiliereRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<ITypeFraisRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeFraisRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IGrilleTarifaireRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeNotationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<INiveauClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<ITypeEvaluationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IUtilisateurRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAppareilRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IStatutEleveRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IStatutEnseignantRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IServiceReverificationMotDePasse>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IServiceDependants>(),
            null,
            ConteneurApplication.Fournisseur.GetRequiredService<IServiceMonCompte>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IJournalAuditRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IGabaritBulletinRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IModelesBulletinRepository>(),
            ConteneurApplication.Fournisseur.GetService<IServiceVisuelsOfficiels>(),
            ConteneurApplication.Fournisseur.GetService<IServiceMatricules>(),
            ConteneurApplication.Fournisseur.GetService<IServiceOrganisationEdt>())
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
        IStatutEleveRepository serviceStatutsEleves, IStatutEnseignantRepository serviceStatutsEnseignants,
        IServiceReverificationMotDePasse? reverification = null, IServiceDependants? dependants = null, IServiceModal? modal = null,
        IServiceMonCompte? monCompte = null, IJournalAuditRepository? journalAudit = null,
        IGabaritBulletinRepository? gabaritsBulletin = null, IModelesBulletinRepository? modelesBulletin = null,
        IServiceVisuelsOfficiels? visuelsOfficiels = null, IServiceMatricules? matricules = null,
        IServiceOrganisationEdt? organisationEdt = null)
    {
        General = new ParametresGeneralViewModel(serviceEtablissement, visuelsOfficiels);
        General.PropertyChanged += SurChangementGeneral;
        General.IdentiteDemandee += () => SelectionnerOnglet("general");
        Signature = new ParametresSignatureViewModel(serviceEtablissement, visuelsOfficiels, reverification ?? new ServiceReverificationMotDePasse());
        Structure = new ParametresStructureViewModel(
            serviceEtablissement, serviceTypesEnseignement, serviceCyclesActifs, reverification ?? new ServiceReverificationMotDePasse());
        Academique = new ParametresAcademiqueViewModel(
            new AnneesScolairesViewModel(serviceAnneesScolaires, servicePeriodesNotation, dependants, modal),
            new ReglesAcademiquesViewModel(serviceEtablissement, matricules, organisationEdt),
            new NiveauxFilieresViewModel(serviceNiveauxClasses, serviceCyclesActifs, serviceTypesFilieres, serviceFilieres, Structure, dependants, modal),
            new TypesEvaluationViewModel(serviceTypesEvaluation, dependants, modal),
            new StatutsElevesViewModel(serviceStatutsEleves),
            new StatutsEnseignantsViewModel(serviceStatutsEnseignants),
            gabaritsBulletin is not null && modelesBulletin is not null
                ? new ModelesBulletinViewModel(gabaritsBulletin, serviceNiveauxClasses, modelesBulletin, modal)
                : null);
        Academique.Regles.PropertyChanged += SurChangementRegles;
        Academique.PropertyChanged += SurChangementAcademique;
        Academique.Carte = OngletVisibleCarte ? General : null;
        Frais = new ParametresFraisViewModel(
            serviceTypesFrais, servicePeriodesFrais, serviceGrillesTarifaires, serviceNiveauxClasses, serviceEtablissement, serviceTypesEnseignement, dependants, modal);
        Securite = new ParametresSecuriteViewModel(serviceUtilisateurs, serviceAppareils, monCompte, journalAudit, modal);
        Securite.NavigationDemandee += (_, cle) => NavigationDemandee?.Invoke(this, cle);

        // "Mon profil" (badge du pied de sidebar, Controls/AppShell) pose cet
        // onglet juste avant de naviguer ici — même patron que
        // ContextePremiereConnexion.MotDePasseActuel (MainViewModel), lu une
        // seule fois puis remis à null pour ne pas s'imposer sur une
        // prochaine ouverture normale (clic sur l'item de nav "Paramètres").
        if (ContexteParametres.OngletInitial is { } ongletInitial)
        {
            OngletCle = ongletInitial;
            ContexteParametres.OngletInitial = null;

            // Arrivé directement sur « Compte et sécurité » (badge « Mon profil », retour du Journal d'audit) : l'onglet doit se remplir lui aussi.
            if (ongletInitial == "securite")
            {
                _ = Securite.ActualiserAsync();
            }
        }

        if (!OngletEstVisible(OngletCle))
        {
            OngletCle = PremierOngletVisible();
        }
    }
}
