using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Metadata;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Un élément de navigation de la sidebar (design-system.css:123-143,
/// .nav-item / .nav-item-badge). "Cle" est comparé à
/// <see cref="AppShell.NavActif"/> pour déterminer l'état actif — ce n'est
/// pas une URL ni un nom d'écran réel : la vraie navigation (fin de feuille
/// de route, hors périmètre de cette tâche) décidera elle-même du sens à
/// donner à cette clé.
/// </summary>
/// <param name="Cle">Identifiant stable comparé à <see cref="AppShell.NavActif"/>.</param>
/// <param name="Libelle">Texte affiché.</param>
/// <param name="IconeCle">Clé de ressource StreamGeometry (Resources/Icons.axaml),
/// résolue via le converter RessourceEnGeometrie déjà utilisé par la galerie
/// de tokens — jamais une Geometry construite directement ici.</param>
/// <param name="Badge">Texte du badge honey (design-system.css:139-143,
/// .nav-item-badge) — null si l'item n'en porte pas (la grande majorité).</param>
public sealed record NavElement(string Cle, string Libelle, string IconeCle, string? Badge = null);

/// <summary>
/// Un groupe de la navigation (design-system.css:118-121, .nav-group /
/// .nav-group-label). "Libelle" est null pour le premier groupe
/// d'eleves.html:27-28 (Tableau de bord), qui ne porte aucun
/// nav-group-label dans la maquette.
/// </summary>
public sealed record NavGroupe(string? Libelle, IReadOnlyList<NavElement> Elements);

/// <summary>Projection interne d'un <see cref="NavElement"/> pour l'affichage :
/// mêmes champs, plus <see cref="EstActif"/> déjà résolu contre
/// <see cref="AppShell.NavActif"/> au moment de la construction — le gabarit
/// n'a ainsi jamais à comparer deux chaînes lui-même (pas de converter à
/// deux entrées nécessaire, voir le commentaire de tête d'AppShell sur ce
/// choix).</summary>
public sealed record NavElementAffiche(string Cle, string Libelle, string IconeCle, string? Badge, bool EstActif);

/// <summary>Projection interne d'un <see cref="NavGroupe"/>, même raison
/// d'être que <see cref="NavElementAffiche"/>.</summary>
public sealed record NavGroupeAffiche(string? Libelle, IReadOnlyList<NavElementAffiche> Elements);

/// <summary>
/// La coquille d'application (sidebar de navigation + contenu), posée UNE
/// FOIS pour les 34 écrans métier restants qui la partagent tous
/// (design-system.css §3, :72-186 ; exemple d'usage complet : eleves.html:
/// 14-75). Structure : Grid deux colonnes, SidebarW puis * — la sidebar en
/// colonne 0, <see cref="Content"/> (la page hôte) en colonne 1.
///
/// DONNÉES DE NAVIGATION FIGÉES : <see cref="NavGroups"/> a pour valeur par
/// défaut la structure exacte d'eleves.html:25-53 (mêmes groupes, mêmes
/// libellés, mêmes icônes) — la même sidebar sur tous les écrans, rien ne
/// varie encore d'un écran à l'autre. C'est une StyledProperty ordinaire
/// (pas figée en dur dans le gabarit XAML ni déportée dans un
/// AppShellViewModel séparé) : choix le plus simple qui laisse la porte
/// ouverte à un futur remplacement (menu dynamique selon les droits de
/// l'utilisateur, par exemple) sans toucher au gabarit ni exiger qu'un hôte
/// fournisse un ViewModel juste pour instancier la coquille — un
/// TextBlock "Contenu de démonstration" suffit déjà à voir la sidebar
/// complète (voir Views/ShellDemoView.axaml).
///
/// NAVIGATION : <see cref="NavigationDemandee"/> est un point d'extension,
/// PAS une navigation. AppShell ne route rien lui-même — un clic sur un
/// nav-item lève l'événement avec la Cle de l'élément cliqué, à charge de
/// l'hôte (ou plus tard de MainViewModel) d'y réagir. La vraie navigation
/// est explicitement hors périmètre de cette tâche (fin de feuille de
/// route).
///
/// HORS PÉRIMÈTRE (voir le rapport de tâche pour le détail) : tiroir
/// mobile (.drawer-scrim, .mobile-topbar).
///
/// REPLI AUTOMATIQUE DE LA SIDEBAR (<see cref="EstReplie"/>, ajouté lors du
/// chantier "responsive fenêtre desktop") : reprend le breakpoint déjà
/// défini dans le prototype de référence jamais implémenté jusqu'ici
/// (PLAN/prototype/design-system.css, section "15. Responsive",
/// @media (max-width: 1024px)) — sidebar réduite au jeton "SidebarWCollapsed"
/// (Dimensions.axaml, icônes seules), libellés de marque/nav-item/
/// nav-group/org-switcher masqués. Volontairement PAS le tiroir mobile (.drawer-scrim,
/// .mobile-topbar, @media max-width:767px du même prototype) : la fenêtre
/// a un plancher (MainWindow.axaml, MinWidth/MinHeight) qui empêche
/// d'atteindre cette largeur — portée tranchée avec l'utilisateur (desktop
/// redimensionné, jamais une vraie cible tablette/mobile, les projets
/// Android/iOS/Browser de ce client restant des squelettes Avalonia par
/// défaut, jamais développés). Le changement de thème depuis le menu du
/// pied de sidebar (bascule rapide clair/sombre) et la palette de
/// commandes réelle derrière .sidebar-search (élèves/enseignants/classes/
/// écrans, RAPPORT.md §91) sont dans le périmètre — voir
/// <see cref="BasculerThemeCommand"/>/<see cref="RechercheDemandee"/>/RAPPORT.md.
/// </summary>
public class AppShell : TemplatedControl
{
    /// <summary>Reprise exacte d'eleves.html:25-53 : mêmes groupes, mêmes
    /// libellés, mêmes icônes (clés de Resources/Icons.axaml), même ordre.
    /// "Finances" est le seul item à porter un badge (:44) — Badge=null ici
    /// (2026-10-07, audit dédié : le "47" figé en dur a été retiré) ;
    /// <see cref="ChargerBadgeFinancesAsync"/> le remplace par le vrai nombre
    /// d'échéanciers en retard une fois cette instance construite, ou le
    /// laisse absent s'il n'y en a aucun. Déclaré en tout premier dans la
    /// classe : les initialiseurs de champ statique s'exécutent dans l'ordre
    /// du texte, et NavGroupsProperty ci-dessous en a besoin déjà construit
    /// pour sa propre valeur par défaut.</summary>
    private static readonly IReadOnlyList<NavGroupe> GroupesParDefaut =
    [
        new(null,
        [
            new("tableau-de-bord", "Tableau de bord", "IconDashboard"),
        ]),
        new("Pédagogie",
        [
            new("eleves", "Élèves", "IconUsers"),
            new("enseignants", "Enseignants", "IconUserCheck"),
            new("classes", "Classes", "IconLayers"),
            // Module Emploi du temps (2026-09-21, recommandation UX/UI
            // validée) : jusqu'ici accessible seulement depuis le menu "…"
            // d'une fiche Classe/Enseignant (voir ClassesFicheViewModel/
            // EnseignantsFicheViewModel), sans point d'entrée direct — un
            // vrai item de sidebar était l'un des manques explicitement
            // demandés.
            new("emploi-du-temps", "Emploi du temps", "IconCalendar"),
            // Module Gestion des stages (2026-09-21, recommandation UX/UI
            // validée) : réservé aux élèves de filière professionnelle (Bac
            // Pro), filtré côté écran/modale (voir StagesListeViewModel/
            // StageViewModel). Décision révisée (2026-10-10, avis de
            // l'utilisateur) : l'item restait jusqu'ici TOUJOURS visible,
            // même pour un établissement 100 % général, avec un simple état
            // vide — ce choix datait d'avant l'introduction d'une config
            // explicite des types d'enseignement actifs
            // (EtablissementTypeEnseignementActif, Paramètres > Académique).
            // Cette config existant désormais, <see cref="MasquerStagesSiProfessionnelInactifAsync"/>
            // retire cet item à la construction si "Professionnel" n'est pas
            // activé pour cet établissement — même politique tolérante que
            // <see cref="ChargerBadgeFinancesAsync"/> (jamais bloquant,
            // silencieux si la résolution échoue).
            new("stages", "Stages", "IconBuilding"),
            new("matieres", "Matières", "IconBook"),
        ]),
        new("Suivi",
        [
            new("notes", "Notes & bulletins", "IconEdit"),
            new("presences", "Présences", "IconAttendance"),
            new("examens", "Examens", "IconGraduationCap"),
        ]),
        new("Administration",
        [
            new("finances", "Finances", "IconWallet"),
            new("documents", "Documents", "IconFileText"),
            new("statistiques", "Statistiques", "IconBarChart"),
        ]),
        new("Système",
        [
            new("utilisateurs", "Utilisateurs", "IconKey"),
            new("parametres", "Paramètres", "IconSliders"),
            // Nouvel écran (2026-09-24, voir
            // docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md) :
            // visibilité des conflits de synchronisation (JournalConflit).
            // V1 "Conflits" seulement — la Quarantaine (ChangementSortant)
            // attend un repository local côté Sidikou.
            new("anomalies-synchronisation", "Anomalies de synchronisation", "IconAlertTriangle"),
        ]),
    ];

    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<AppShell, object?>(nameof(Content));

    public static readonly StyledProperty<string?> NavActifProperty =
        AvaloniaProperty.Register<AppShell, string?>(nameof(NavActif));

    public static readonly StyledProperty<IReadOnlyList<NavGroupe>> NavGroupsProperty =
        AvaloniaProperty.Register<AppShell, IReadOnlyList<NavGroupe>>(nameof(NavGroups), defaultValue: GroupesParDefaut);

    public static readonly DirectProperty<AppShell, IReadOnlyList<NavGroupeAffiche>> NavGroupsAffichesProperty =
        AvaloniaProperty.RegisterDirect<AppShell, IReadOnlyList<NavGroupeAffiche>>(
            nameof(NavGroupsAffiches), o => o.NavGroupsAffiches);

    public static readonly DirectProperty<AppShell, string> EtatSynchroIconeProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string>(nameof(EtatSynchroIcone), o => o.EtatSynchroIcone);

    public static readonly DirectProperty<AppShell, string> EtatSynchroTexteProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string>(nameof(EtatSynchroTexte), o => o.EtatSynchroTexte);

    /// <summary>RAPPORT.md §78 : le pied de sidebar devient un vrai panneau
    /// interactif (Flyout), plus un chip muet — ces propriétés portent ce
    /// que ce panneau affiche en plus du statut brut ci-dessus.</summary>
    public static readonly DirectProperty<AppShell, bool> EstSynchroEnCoursProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(EstSynchroEnCours), o => o.EstSynchroEnCours);

    /// <summary>Simple négation d'<see cref="EstSynchroEnCours"/>, posée en
    /// propriété à part plutôt qu'avec l'opérateur "!" dans le gabarit : pas
    /// de précédent dans ce fichier pour "!" combiné à TemplateBinding
    /// (seulement vu avec Binding ordinaire ailleurs), donc écarté par
    /// prudence plutôt que supposé fonctionner.</summary>
    public static readonly DirectProperty<AppShell, bool> EstSynchroDisponibleProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(EstSynchroDisponible), o => o.EstSynchroDisponible);

    public static readonly DirectProperty<AppShell, int> NombreChangementsEnAttenteProperty =
        AvaloniaProperty.RegisterDirect<AppShell, int>(nameof(NombreChangementsEnAttente), o => o.NombreChangementsEnAttente);

    public static readonly DirectProperty<AppShell, int> NombreAnomaliesProperty =
        AvaloniaProperty.RegisterDirect<AppShell, int>(nameof(NombreAnomalies), o => o.NombreAnomalies);

    /// <summary>Texte affiché dans le Flyout — null si 0 (alors masqué),
    /// jamais recalculé par le gabarit : AvaloniaProperty n'a pas
    /// l'équivalent d'un getter calculé notifiant seul sur un changement
    /// d'une AUTRE propriété (contrairement à CommunityToolkit.Mvvm côté
    /// ViewModel), donc posé explicitement à chaque changement de
    /// <see cref="NombreChangementsEnAttente"/>/<see cref="NombreAnomalies"/>
    /// (voir ChargerCompteursAsync).</summary>
    public static readonly DirectProperty<AppShell, string?> ChangementsEnAttenteTexteProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(ChangementsEnAttenteTexte), o => o.ChangementsEnAttenteTexte);

    public static readonly DirectProperty<AppShell, string?> AnomaliesTexteProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(AnomaliesTexte), o => o.AnomaliesTexte);

    /// <summary>Travail 17e : confirmation après « Synchroniser maintenant ».</summary>
    public static readonly DirectProperty<AppShell, string?> SuccesSynchroManuelleProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(SuccesSynchroManuelle), o => o.SuccesSynchroManuelle);
    private string? _succesSynchroManuelle;
    public string? SuccesSynchroManuelle { get => _succesSynchroManuelle; private set => SetAndRaise(SuccesSynchroManuelleProperty, ref _succesSynchroManuelle, value); }

    /// <summary>Travail 17e : texte de réussite selon ce qui est parti.</summary>
    public static string MessageSynchroReussie(int avant, int apres)
    {
        var envoyees = Math.Max(0, avant - apres);
        var partie = envoyees switch { 0 => "Tout est à jour.", 1 => "1 saisie envoyée.", _ => $"{envoyees} saisies envoyées." };
        return apres > 0 ? $"Synchronisation réussie. {partie} {apres} en cours d'envoi." : $"Synchronisation réussie. {partie}";
    }

    public static readonly DirectProperty<AppShell, string?> ErreurSynchroManuelleProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(ErreurSynchroManuelle), o => o.ErreurSynchroManuelle);

    /// <summary>Vrai quand <see cref="ErreurSynchroManuelle"/> vient spécifiquement d'une
    /// session expirée (2026-10-10) — pilote l'affichage du bouton "Se reconnecter" dans le
    /// Flyout, en plus du message d'erreur lui-même.</summary>
    public static readonly DirectProperty<AppShell, bool> SessionSynchroExpireeProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(SessionSynchroExpiree), o => o.SessionSynchroExpiree);

    /// <summary>Badge du pied de sidebar (audit équipe pluridisciplinaire,
    /// RAPPORT.md) : nom/rôle/initiales affichés, jusqu'ici figés en dur
    /// ("Halima Garba"/"Secrétariat"/"HG") — désormais lus sur
    /// <see cref="SessionUtilisateur"/>, remplie par ServiceAuthentification/
    /// ServiceAuthLocale à la connexion. Pas de StyledProperty pour la source
    /// (SessionUtilisateur n'est jamais un paramètre externe, comme
    /// EtatSynchronisation plus haut) : juste des DirectProperty en
    /// lecture, recalculées à la construction (une AppShell par navigation,
    /// jamais réutilisée).</summary>
    public static readonly DirectProperty<AppShell, string> NomUtilisateurAfficheProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string>(nameof(NomUtilisateurAffiche), o => o.NomUtilisateurAffiche);

    /// <summary>Null si non connecté (écrans de démonstration hors session,
    /// ex. galerie de tokens) — masque la 2e ligne du badge plutôt que
    /// d'inventer un rôle, voir Resources/Controls/AppShell.axaml.</summary>
    public static readonly DirectProperty<AppShell, string?> RoleUtilisateurAfficheProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(RoleUtilisateurAffiche), o => o.RoleUtilisateurAffiche);

    /// <summary>Travail 8e : « Enseignement général » ou « Enseignement professionnel » sous la marque ; null tant que le type n'est pas unique.</summary>
    public static readonly DirectProperty<AppShell, string?> ProfilEnseignementTexteProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(ProfilEnseignementTexte), o => o.ProfilEnseignementTexte);

    public static readonly DirectProperty<AppShell, bool> ProfilEstProfessionnelProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(ProfilEstProfessionnel), o => o.ProfilEstProfessionnel);

    private string? _profilEnseignementTexte;
    private bool _profilEstProfessionnel;

    public string? ProfilEnseignementTexte
    {
        get => _profilEnseignementTexte;
        private set => SetAndRaise(ProfilEnseignementTexteProperty, ref _profilEnseignementTexte, value);
    }

    /// <summary>Travail 13b : voyant de synchronisation (vert à jour, orange en attente, rouge bloquée depuis plus de 2 jours).</summary>
    public static readonly DirectProperty<AppShell, string> VoyantSynchroProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string>(nameof(VoyantSynchro), o => o.VoyantSynchro);
    public static readonly DirectProperty<AppShell, string?> SynchroBloqueeTexteProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(SynchroBloqueeTexte), o => o.SynchroBloqueeTexte);
    private string _voyantSynchro = "ok";
    private string? _synchroBloqueeTexte;
    public string VoyantSynchro { get => _voyantSynchro; private set => SetAndRaise(VoyantSynchroProperty, ref _voyantSynchro, value); }
    public string? SynchroBloqueeTexte { get => _synchroBloqueeTexte; private set => SetAndRaise(SynchroBloqueeTexteProperty, ref _synchroBloqueeTexte, value); }

    public const int JoursAvantBlocage = 2;

    public const int JoursAvantRappelHorsLigne = 7;

    /// <summary>« ok », « attente », « horsligne » ou « bloque », avec le texte du panneau (aussi utilisé par les tests).
    /// Travail 17d : le rouge est réservé à ce qui demande une action (session, version, refus du serveur) ; un poste
    /// simplement hors ligne reste bleu-gris, avec un rappel doux au-delà de 7 jours. <paramref name="cause"/> null :
    /// aucun échec connu (début de session) ; Autre garde l'ancien comportement (rouge au-delà de 2 jours).</summary>
    public static (string Voyant, string? Texte) EtatVoyantSynchro(int enAttente, DateTime? plusAncienUtc, DateTime maintenantUtc,
        CauseEchecSynchro? cause = CauseEchecSynchro.Autre)
    {
        if (enAttente <= 0) return ("ok", null);
        var jours = plusAncienUtc is { } d ? (int)(maintenantUtc - d).TotalDays : 0;
        var saisies = enAttente == 1 ? "1 saisie" : $"{enAttente} saisies";
        switch (cause)
        {
            case CauseEchecSynchro.Session:
                return ("bloque", $"Reconnectez-vous en ligne pour reprendre l'envoi de {saisies}. Elles restent gardées sur ce poste.");
            case CauseEchecSynchro.PosteTropAncien:
                return ("bloque", $"Ce poste doit être mis à jour pour envoyer ses {saisies}. Elles restent gardées sur ce poste.");
            case CauseEchecSynchro.HorsLigne:
                return ("horsligne", jours >= JoursAvantRappelHorsLigne
                    ? $"Hors ligne depuis {jours} jours : reconnectez ce poste à Internet pour envoyer {saisies}. Rien n'est perdu."
                    : $"Hors ligne · {saisies} gardées sur ce poste. Elles partiront dès la reconnexion.");
            case CauseEchecSynchro.Refus when jours >= JoursAvantBlocage:
                return ("bloque", $"Le serveur refuse l'envoi depuis {jours} jours : contactez l'administrateur. Vos saisies restent gardées sur ce poste.");
            case CauseEchecSynchro.Autre when jours >= JoursAvantBlocage:
                return ("bloque", $"Synchronisation bloquée depuis {jours} jours : contactez l'administrateur. Vos saisies restent gardées sur ce poste.");
            default:
                return ("attente", null);
        }
    }

    public static readonly Avalonia.Data.Converters.IValueConverter ConvertisseurVoyant =
        new Avalonia.Data.Converters.FuncValueConverter<string?, Avalonia.Media.IBrush?>(v =>
            Avalonia.Application.Current?.FindResource(v switch { "bloque" => "DangerBrush", "attente" => "HoneyBrush", "horsligne" => "InfoBrush", _ => "SuccessBrush" }) as Avalonia.Media.IBrush);

    /// <summary>Travail 14b : bandeau bleu « nouvelle version prête » et bulle verte « à jour ».</summary>
    public static readonly DirectProperty<AppShell, string?> MiseAJourTexteProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(MiseAJourTexte), o => o.MiseAJourTexte);
    public static readonly DirectProperty<AppShell, bool> MiseAJourVisibleProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(MiseAJourVisible), o => o.MiseAJourVisible);
    public static readonly DirectProperty<AppShell, string?> MessageAJourProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(MessageAJour), o => o.MessageAJour);
    public static readonly DirectProperty<AppShell, bool> MessageAJourVisibleProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(MessageAJourVisible), o => o.MessageAJourVisible);
    private string? _miseAJourTexte, _messageAJour;
    private bool _miseAJourVisible, _messageAJourVisible;
    public string? MiseAJourTexte { get => _miseAJourTexte; private set => SetAndRaise(MiseAJourTexteProperty, ref _miseAJourTexte, value); }
    public bool MiseAJourVisible { get => _miseAJourVisible; private set => SetAndRaise(MiseAJourVisibleProperty, ref _miseAJourVisible, value); }
    public string? MessageAJour { get => _messageAJour; private set => SetAndRaise(MessageAJourProperty, ref _messageAJour, value); }
    public bool MessageAJourVisible { get => _messageAJourVisible; private set => SetAndRaise(MessageAJourVisibleProperty, ref _messageAJourVisible, value); }
    public ICommand InstallerMiseAJourCommand { get; }
    public ICommand MiseAJourAFermetureCommand { get; }
    public ICommand FermerMessageAJourCommand { get; }

    /// <summary>Texte du bandeau selon l'état (aussi utilisé par les tests).</summary>
    public static string? TexteMiseAJour(MiseAJourPrete? prete, bool aLaFermeture, string? erreur) =>
        prete is null ? null
        : erreur ?? (aLaFermeture
            ? $"La version {prete.Version} s'installera quand vous fermerez GénieSchool."
            : $"Nouvelle version {prete.Version} prête." + (string.IsNullOrWhiteSpace(prete.Nouveautes) ? "" : " " + prete.Nouveautes));

    private string? _erreurMiseAJour;

    private void SurMiseAJourChangee() => Dispatcher.UIThread.Post(AppliquerMiseAJour);

    private void AppliquerMiseAJour()
    {
        // Audit S2 : une annonce mal signée s'affiche aussi (sans mise à jour prête), dans le même bandeau.
        MiseAJourTexte = TexteMiseAJour(MiseAJourPoste.Prete, MiseAJourPoste.InstallerALaFermeture, _erreurMiseAJour) ?? MiseAJourPoste.AnomalieSignature;
        MiseAJourVisible = MiseAJourTexte is not null;
        MessageAJour = MiseAJourPoste.MessageAJour;
        MessageAJourVisible = MessageAJour is not null;
    }

    private async Task InstallerMiseAJourAsync()
    {
        var service = ConteneurApplication.Fournisseur.GetRequiredService<ServiceSynchronisationArrierePlan>();
        _erreurMiseAJour = await MiseAJourPoste.InstallerMaintenantAsync(service.SynchroniserMaintenantAsync, CancellationToken.None);
        if (_erreurMiseAJour is null && Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime bureau)
        {
            bureau.Shutdown(); // l'installateur rouvre GénieSchool une fois fini
            return;
        }
        AppliquerMiseAJour();
    }

    /// <summary>Travail 12b : l'année affichée (AnneeActive), son statut et le bandeau « lecture seule ».</summary>
    public static readonly DirectProperty<AppShell, string?> AnneeAfficheeProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(AnneeAffichee), o => o.AnneeAffichee);
    public static readonly DirectProperty<AppShell, string?> AnneeStatutTexteProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(AnneeStatutTexte), o => o.AnneeStatutTexte);
    public static readonly DirectProperty<AppShell, bool> AnneeLectureSeuleProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(AnneeLectureSeule), o => o.AnneeLectureSeule);
    public static readonly DirectProperty<AppShell, bool> AnneeEnPreparationProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(AnneeEnPreparation), o => o.AnneeEnPreparation);
    public static readonly DirectProperty<AppShell, IReadOnlyList<ChoixAnnee>> AnneesChoixProperty =
        AvaloniaProperty.RegisterDirect<AppShell, IReadOnlyList<ChoixAnnee>>(nameof(AnneesChoix), o => o.AnneesChoix);
    public static readonly DirectProperty<AppShell, string?> AnneeCourteProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(AnneeCourte), o => o.AnneeCourte);
    public static readonly DirectProperty<AppShell, string?> AnneeMessageProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string?>(nameof(AnneeMessage), o => o.AnneeMessage);
    public static readonly DirectProperty<AppShell, bool> AnneeMessageEnErreurProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(AnneeMessageEnErreur), o => o.AnneeMessageEnErreur);

    private string? _anneeAffichee, _anneeStatutTexte;
    private bool _anneeLectureSeule, _anneeEnPreparation;
    private IReadOnlyList<ChoixAnnee> _anneesChoix = [];
    private string? _anneeCourte, _anneeMessage;
    private bool _anneeMessageEnErreur;
    private Avalonia.Threading.DispatcherTimer? _minuterieMessageAnnee;

    public string? AnneeAffichee { get => _anneeAffichee; private set => SetAndRaise(AnneeAfficheeProperty, ref _anneeAffichee, value); }
    public string? AnneeStatutTexte { get => _anneeStatutTexte; private set => SetAndRaise(AnneeStatutTexteProperty, ref _anneeStatutTexte, value); }
    public bool AnneeLectureSeule { get => _anneeLectureSeule; private set => SetAndRaise(AnneeLectureSeuleProperty, ref _anneeLectureSeule, value); }
    public bool AnneeEnPreparation { get => _anneeEnPreparation; private set => SetAndRaise(AnneeEnPreparationProperty, ref _anneeEnPreparation, value); }
    public IReadOnlyList<ChoixAnnee> AnneesChoix { get => _anneesChoix; private set => SetAndRaise(AnneesChoixProperty, ref _anneesChoix, value); }
    /// <summary>Travail 17a : « 26-27 », pour la barre repliée.</summary>
    public string? AnneeCourte { get => _anneeCourte; private set => SetAndRaise(AnneeCourteProperty, ref _anneeCourte, value); }
    /// <summary>Travail 17c : confirmation (ou échec) du changement d'année, effacée après quelques secondes.</summary>
    public string? AnneeMessage { get => _anneeMessage; private set => SetAndRaise(AnneeMessageProperty, ref _anneeMessage, value); }
    public bool AnneeMessageEnErreur { get => _anneeMessageEnErreur; private set => SetAndRaise(AnneeMessageEnErreurProperty, ref _anneeMessageEnErreur, value); }

    public static readonly DirectProperty<AppShell, bool> AnneeEstEnCoursProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(AnneeEstEnCours), o => o.AnneeEstEnCours);
    private bool _anneeEstEnCours;
    public bool AnneeEstEnCours { get => _anneeEstEnCours; private set => SetAndRaise(AnneeEstEnCoursProperty, ref _anneeEstEnCours, value); }

    public static readonly Avalonia.Data.Converters.IValueConverter ConvertisseurStatutAnnee =
        new Avalonia.Data.Converters.FuncValueConverter<string?, string>(s => TexteStatutAnnee(s ?? ""));

    public ICommand ChoisirAnneeCommand { get; }

    /// <summary>Travail 24b : le lien « Revenir à l'année en cours » des bandeaux.</summary>
    public ICommand RevenirAnneeEnCoursCommand { get; }

    /// <summary>Texte du badge selon le statut (aussi utilisé par les tests).</summary>
    public static string TexteStatutAnnee(string statut) => statut switch
    {
        "Cloturee" => "Clôturée · lecture seule",
        "EnPreparation" => "En préparation",
        "EnCours" => "En cours",
        _ => "Statut à vérifier", // Travail 17b : un statut inconnu ne se fait plus passer pour « en cours »
    };

    /// <summary>Travail 17a : « 2026-2027 » devient « 26-27 » ; un autre libellé reste tel quel.</summary>
    public static string LibelleCourt(string libelle)
    {
        var m = System.Text.RegularExpressions.Regex.Match(libelle, @"^\s*\d{2}(\d{2})\s*[-/]\s*\d{2}(\d{2})\s*$");
        return m.Success ? $"{m.Groups[1].Value}-{m.Groups[2].Value}" : libelle;
    }

    /// <summary>Travail 17c : message affiché après un changement d'année.</summary>
    public static string MessageChangementAnnee(AnneeScolaireApiDto annee) => annee.Statut switch
    {
        "Cloturee" => $"Vous consultez {annee.Libelle} : année clôturée, lecture seule.",
        "EnPreparation" => $"Vous consultez {annee.Libelle} : année en préparation.",
        _ => $"Vous consultez {annee.Libelle}, l'année en cours.",
    };

    /// <summary>Travail 17a : les années du menu, de la plus récente à la plus ancienne, celle affichée cochée.</summary>
    public static IReadOnlyList<ChoixAnnee> ConstruireChoix(IEnumerable<AnneeScolaireApiDto> annees, Guid? selectionnee) =>
        annees.OrderByDescending(a => a.DateDebut)
              .Select(a => new ChoixAnnee(a.Id, a.Libelle, a.Statut, TexteStatutAnnee(a.Statut), a.Id == selectionnee))
              .ToList();

    private void AfficherMessageAnnee(string texte, bool erreur)
    {
        AnneeMessage = (erreur ? "⚠ " : "✓ ") + texte; // encre de la barre : lisible sur toutes les palettes
        AnneeMessageEnErreur = erreur;
        _minuterieMessageAnnee?.Stop();
        _minuterieMessageAnnee = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _minuterieMessageAnnee.Tick += (_, _) => { _minuterieMessageAnnee?.Stop(); AnneeMessage = null; };
        _minuterieMessageAnnee.Start();
    }

    private void SurAnneeActiveChangee() => Dispatcher.UIThread.Post(AppliquerAnneeActive);

    private void AppliquerAnneeActive()
    {
        var annee = AnneeActive.Selectionnee;
        AnneesChoix = ConstruireChoix(AnneeActive.Annees, annee?.Id);
        AnneeAffichee = annee?.Libelle;
        AnneeCourte = annee is null ? null : LibelleCourt(annee.Libelle);
        AnneeStatutTexte = annee is null ? null : TexteStatutAnnee(annee.Statut);
        AnneeLectureSeule = annee?.EstCloturee == true;
        AnneeEnPreparation = annee?.Statut == "EnPreparation";
        AnneeEstEnCours = annee is not null && !AnneeLectureSeule && !AnneeEnPreparation;
    }

    private async Task ChargerAnneeActiveAsync()
    {
        try
        {
            if (AnneeActive.Annees.Count == 0)
                await AnneeActive.ChargerAsync(ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>());
        }
        catch
        {
            // Décoratif : sans base (galerie de démonstration), le sélecteur reste simplement masqué.
        }
        AppliquerAnneeActive();
    }

    public bool ProfilEstProfessionnel
    {
        get => _profilEstProfessionnel;
        private set => SetAndRaise(ProfilEstProfessionnelProperty, ref _profilEstProfessionnel, value);
    }

    public static readonly DirectProperty<AppShell, string> InitialesUtilisateurProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string>(nameof(InitialesUtilisateur), o => o.InitialesUtilisateur);

    /// <summary>Bascule rapide clair/sombre du badge (RAPPORT.md) — voir
    /// <see cref="ServiceTheme"/>, source de vérité partagée avec l'onglet
    /// complet Paramètres &gt; Apparence.</summary>
    public static readonly DirectProperty<AppShell, bool> EstThemeSombreProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(EstThemeSombre), o => o.EstThemeSombre);

    public static readonly DirectProperty<AppShell, string> LibelleBasculeThemeProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string>(nameof(LibelleBasculeTheme), o => o.LibelleBasculeTheme);

    public static readonly DirectProperty<AppShell, string> IconeBasculeThemeProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string>(nameof(IconeBasculeTheme), o => o.IconeBasculeTheme);

    /// <summary>Largeur de fenêtre à partir de laquelle la sidebar se replie
    /// (voir <see cref="EstReplie"/>) — reprend tel quel le breakpoint du
    /// prototype de référence, jamais choisi arbitrairement ici.</summary>
    public const double SeuilRepliLargeur = 1024;

    public static readonly DirectProperty<AppShell, bool> EstReplieProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(EstReplie), o => o.EstReplie);

    public static readonly DirectProperty<AppShell, GridLength> SidebarLargeurProperty =
        AvaloniaProperty.RegisterDirect<AppShell, GridLength>(nameof(SidebarLargeur), o => o.SidebarLargeur);

    private IReadOnlyList<NavGroupeAffiche> _navGroupsAffiches = ProjeterGroupes(GroupesParDefaut, null);

    private string _etatSynchroIcone = DeterminerIcone(EtatSynchronisation.DernierCycleReussi, EtatSynchronisation.EstEnCours);
    private string _etatSynchroTexte = DeterminerTexte(EtatSynchronisation.DernierCycleReussi, EtatSynchronisation.DerniereSynchroReussieLe, EtatSynchronisation.EstEnCours);
    private bool _estSynchroEnCours = EtatSynchronisation.EstEnCours;
    private bool _estSynchroDisponible = !EtatSynchronisation.EstEnCours;
    private int _nombreChangementsEnAttente;
    private int _nombreAnomalies;
    private string? _changementsEnAttenteTexte;
    private string? _anomaliesTexte;
    private string? _erreurSynchroManuelle;
    private bool _sessionSynchroExpiree = EtatSynchronisation.CauseDernierEchec == CauseEchecSynchro.Session;

    private string _nomUtilisateurAffiche = CalculerNomAffiche();
    private string? _roleUtilisateurAffiche = CalculerRoleAffiche();
    private string _initialesUtilisateur = CalculerInitiales();
    private bool _estThemeSombre = ServiceTheme.EstSombreActuellement();
    private string _libelleBasculeTheme = DeterminerLibelleBasculeTheme(ServiceTheme.EstSombreActuellement());
    private string _iconeBasculeTheme = DeterminerIconeBasculeTheme(ServiceTheme.EstSombreActuellement());

    private bool _estReplie;
    private GridLength _sidebarLargeur = new(ObtenirLargeurResource("SidebarW", 248));

    /// <summary>Contenu de la page hôte, affiché dans la colonne principale
    /// (à droite de la sidebar).</summary>
    [Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>Clé du nav-item actuellement actif (design-system.css:133-137,
    /// .nav-item.is-active). Null ou une clé absente de <see cref="NavGroups"/>
    /// -> aucun item marqué actif, comme la maquette quand aucune classe
    /// is-active n'est posée.</summary>
    public string? NavActif
    {
        get => GetValue(NavActifProperty);
        set => SetValue(NavActifProperty, value);
    }

    /// <summary>Structure de la navigation. Valeur par défaut : la sidebar
    /// d'eleves.html:25-53, identique sur tous les écrans pour l'instant
    /// (voir le commentaire de tête de la classe).</summary>
    public IReadOnlyList<NavGroupe> NavGroups
    {
        get => GetValue(NavGroupsProperty);
        set => SetValue(NavGroupsProperty, value);
    }

    /// <summary>Projection affichable de <see cref="NavGroups"/>, EstActif déjà
    /// résolu contre <see cref="NavActif"/> — c'est elle que le gabarit lie,
    /// jamais NavGroups directement. Recalculée par
    /// <see cref="OnPropertyChanged"/> à chaque changement de NavGroups ou
    /// NavActif.</summary>
    public IReadOnlyList<NavGroupeAffiche> NavGroupsAffiches
    {
        get => _navGroupsAffiches;
        private set => SetAndRaise(NavGroupsAffichesProperty, ref _navGroupsAffiches, value);
    }

    /// <summary>Clé de ressource de l'icône du pied de sidebar
    /// (Resources/Controls/AppShell.axaml, ".sync-status") — recalculée à
    /// chaque (re)construction d'AppShell (une nouvelle instance par
    /// navigation, voir le commentaire de tête de la classe) et à chaque
    /// EtatSynchronisation.Changed tant que cette instance est affichée.</summary>
    public string EtatSynchroIcone
    {
        get => _etatSynchroIcone;
        private set => SetAndRaise(EtatSynchroIconeProperty, ref _etatSynchroIcone, value);
    }

    /// <summary>Texte du pied de sidebar — voir <see cref="EtatSynchroIcone"/>.</summary>
    public string EtatSynchroTexte
    {
        get => _etatSynchroTexte;
        private set => SetAndRaise(EtatSynchroTexteProperty, ref _etatSynchroTexte, value);
    }

    /// <summary>Un cycle (automatique ou manuel) tourne en ce moment — désactive
    /// le bouton "Synchroniser maintenant" du Flyout et y affiche son spinner
    /// (Classes.loading, Resources/Controls/AppShellStyles.axaml).</summary>
    public bool EstSynchroEnCours
    {
        get => _estSynchroEnCours;
        private set => SetAndRaise(EstSynchroEnCoursProperty, ref _estSynchroEnCours, value);
    }

    /// <summary>Voir <see cref="EstSynchroDisponibleProperty"/>.</summary>
    public bool EstSynchroDisponible
    {
        get => _estSynchroDisponible;
        private set => SetAndRaise(EstSynchroDisponibleProperty, ref _estSynchroDisponible, value);
    }

    /// <summary>Nombre de changements dans l'Outbox local, pas encore envoyés
    /// (ni en quarantaine) — affiché dans le Flyout du pied de sidebar.
    /// 0 par défaut jusqu'à ce que <see cref="ChargerCompteursAsync"/>
    /// réponde (jamais -1/null : avant la première réponse, le Flyout ne
    /// montre simplement aucune ligne "en attente", jamais une valeur
    /// inventée).</summary>
    public int NombreChangementsEnAttente
    {
        get => _nombreChangementsEnAttente;
        private set => SetAndRaise(NombreChangementsEnAttenteProperty, ref _nombreChangementsEnAttente, value);
    }

    /// <summary>Nombre d'éléments en quarantaine (voir l'écran "Anomalies de
    /// synchronisation") — volontairement limité à la quarantaine locale,
    /// jamais aux conflits serveur (JournalConflit) : ce compteur est
    /// recalculé à chaque navigation (AppShell recréé, voir le commentaire de
    /// tête de la classe) et doit rester 100% local/hors-ligne, sans appel
    /// réseau sur le chemin critique de chaque changement d'écran.</summary>
    public int NombreAnomalies
    {
        get => _nombreAnomalies;
        private set => SetAndRaise(NombreAnomaliesProperty, ref _nombreAnomalies, value);
    }

    /// <summary>Accord singulier/pluriel posé ici plutôt qu'en XAML (pas de
    /// MultiBinding StringFormat propre pour un pluriel conditionnel) — voir
    /// le commentaire de <see cref="ChangementsEnAttenteTexteProperty"/>.</summary>
    public string? ChangementsEnAttenteTexte
    {
        get => _changementsEnAttenteTexte;
        private set => SetAndRaise(ChangementsEnAttenteTexteProperty, ref _changementsEnAttenteTexte, value);
    }

    public string? AnomaliesTexte
    {
        get => _anomaliesTexte;
        private set => SetAndRaise(AnomaliesTexteProperty, ref _anomaliesTexte, value);
    }

    /// <summary>Message d'échec du déclenchement manuel ("Synchroniser
    /// maintenant") — jamais le détail technique brut d'une exception, voir
    /// <see cref="SynchroniserMaintenantAsync"/>.</summary>
    public string? ErreurSynchroManuelle
    {
        get => _erreurSynchroManuelle;
        private set => SetAndRaise(ErreurSynchroManuelleProperty, ref _erreurSynchroManuelle, value);
    }

    /// <summary>Voir <see cref="SessionSynchroExpireeProperty"/>.</summary>
    public bool SessionSynchroExpiree
    {
        get => _sessionSynchroExpiree;
        private set => SetAndRaise(SessionSynchroExpireeProperty, ref _sessionSynchroExpiree, value);
    }

    /// <summary>Nom affiché dans le badge du pied de sidebar — voir
    /// <see cref="NomUtilisateurAfficheProperty"/>.</summary>
    public string NomUtilisateurAffiche
    {
        get => _nomUtilisateurAffiche;
        private set => SetAndRaise(NomUtilisateurAfficheProperty, ref _nomUtilisateurAffiche, value);
    }

    /// <summary>Voir <see cref="RoleUtilisateurAfficheProperty"/>.</summary>
    public string? RoleUtilisateurAffiche
    {
        get => _roleUtilisateurAffiche;
        private set => SetAndRaise(RoleUtilisateurAfficheProperty, ref _roleUtilisateurAffiche, value);
    }

    /// <summary>Voir <see cref="InitialesUtilisateurProperty"/>.</summary>
    public string InitialesUtilisateur
    {
        get => _initialesUtilisateur;
        private set => SetAndRaise(InitialesUtilisateurProperty, ref _initialesUtilisateur, value);
    }

    /// <summary>Voir <see cref="EstThemeSombreProperty"/>.</summary>
    public bool EstThemeSombre
    {
        get => _estThemeSombre;
        private set => SetAndRaise(EstThemeSombreProperty, ref _estThemeSombre, value);
    }

    /// <summary>Texte de l'item "Thème sombre"/"Thème clair" du badge — reflète
    /// toujours l'ACTION que le clic va effectuer, jamais l'état actuel tout
    /// seul (sans quoi "Thème sombre" pourrait autant signifier "le thème est
    /// sombre" que "passer en sombre" — ambigu).</summary>
    public string LibelleBasculeTheme
    {
        get => _libelleBasculeTheme;
        private set => SetAndRaise(LibelleBasculeThemeProperty, ref _libelleBasculeTheme, value);
    }

    public string IconeBasculeTheme
    {
        get => _iconeBasculeTheme;
        private set => SetAndRaise(IconeBasculeThemeProperty, ref _iconeBasculeTheme, value);
    }

    /// <summary>Vrai sous <see cref="SeuilRepliLargeur"/> de largeur de
    /// fenêtre — masque les libellés de marque/nav-item/nav-group/
    /// org-switcher et centre les nav-item (voir Resources/Controls/
    /// AppShell.axaml), recalculé à chaque changement de <see cref="Visual.Bounds"/>
    /// (voir <see cref="OnPropertyChanged"/>).</summary>
    public bool EstReplie
    {
        get => _estReplie;
        private set => SetAndRaise(EstReplieProperty, ref _estReplie, value);
    }

    /// <summary>Largeur réelle de la colonne sidebar — jeton "SidebarWCollapsed"
    /// repliée, "SidebarW" sinon (Dimensions.axaml). C'est elle que le
    /// gabarit lie, jamais <see cref="EstReplie"/> directement dans un
    /// convertisseur de largeur.</summary>
    public GridLength SidebarLargeur
    {
        get => _sidebarLargeur;
        private set => SetAndRaise(SidebarLargeurProperty, ref _sidebarLargeur, value);
    }

    /// <summary>Commande du bouton "Synchroniser maintenant" du Flyout.</summary>
    public ICommand SynchroniserMaintenantCommand { get; }

    /// <summary>"Mon profil" du badge (RAPPORT.md) : navigue vers Paramètres
    /// directement sur l'onglet "Compte et sécurité" — aucun écran "Profil"
    /// séparé n'existe, et n'en créer un ferait doublon avec cet onglet qui
    /// porte déjà l'identité/la sécurité du compte connecté.</summary>
    public ICommand VoirMonProfilCommand { get; }

    /// <summary>"Guide d'utilisation" du badge (2026-10-28) : ouvre le guide, chapitre par chapitre.</summary>
    public ICommand OuvrirGuideUtilisationCommand { get; }

    /// <summary>Bascule rapide clair/sombre du badge — voir <see cref="ServiceTheme"/>.</summary>
    public ICommand BasculerThemeCommand { get; }

    /// <summary>"Se déconnecter" du badge — demande confirmation, puis vide
    /// la session (RAM + cache disque), arrête la synchro en tâche de fond et
    /// ramène à l'écran de connexion.</summary>
    public ICommand SeDeconnecterCommand { get; }

    /// <summary>"Se reconnecter" du Flyout de synchro (2026-10-10, signalement réel
    /// "la synchronisation a un problème" — la vraie cause était une session expirée,
    /// jamais signalée comme telle jusqu'ici). Même nettoyage que
    /// <see cref="SeDeconnecterCommand"/> (session RAM + cache disque, synchro arrêtée),
    /// mais sans confirmation : contrairement à "Se déconnecter", il ne s'agit pas d'une
    /// action destructive demandée par l'utilisateur — c'est la suite immédiate d'un
    /// problème déjà diagnostiqué, une confirmation ne ferait que ralentir la
    /// récupération.</summary>
    public ICommand SeReconnecterCommand { get; }

    /// <summary>Levé quand un nav-item est cliqué, avec sa Cle. Point
    /// d'extension pour la vraie navigation (voir le commentaire de tête de
    /// la classe) — AppShell ne s'y abonne jamais lui-même.</summary>
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Levé quand le bouton "sidebar-search" est cliqué (RAPPORT.md §91) — même point
    /// d'extension que <see cref="NavigationDemandee"/>, sans payload : AppShell ne décide jamais
    /// lui-même d'ouvrir quoi que ce soit, à charge de l'hôte (MainViewModel) d'ouvrir la palette de
    /// recherche réelle. Le même raccourci clavier global (Ctrl/Cmd+K, MainWindow.axaml) déclenche
    /// la même action sans passer par cet événement, puisqu'aucune instance d'AppShell stable
    /// n'existe entre deux navigations (une nouvelle est reconstruite à chaque écran) — un
    /// KeyBinding fixe ne peut viser qu'une commande qui ne change jamais, donc MainViewModel.
    /// OuvrirRechercheCommand porte la même logique une seule fois, appelée des deux côtés.</summary>
    public event EventHandler? RechercheDemandee;

    /// <summary>Flèche ← (Tâche 5) : comme <see cref="RechercheDemandee"/>, l'hôte (MainViewModel) tient l'historique et décide.</summary>
    public event EventHandler? RetourDemande;

    public ICommand RevenirCommand { get; }

    public static readonly StyledProperty<bool> PeutRevenirProperty = AvaloniaProperty.Register<AppShell, bool>(nameof(PeutRevenir));

    /// <summary>Vrai s'il existe un écran précédent : la flèche n'est affichée que dans ce cas.</summary>
    public bool PeutRevenir
    {
        get => GetValue(PeutRevenirProperty);
        set => SetValue(PeutRevenirProperty, value);
    }

    /// <summary>Commande du bouton "sidebar-search" (Resources/Controls/AppShell.axaml) — ne fait
    /// que lever <see cref="RechercheDemandee"/>, comme <see cref="NaviguerCommand"/> le fait pour
    /// NavigationDemandee.</summary>
    public ICommand OuvrirRechercheCommand { get; }

    /// <summary>Commande liée par le gabarit à chaque Button.nav-item
    /// (Resources/Controls/AppShell.axaml) : CommandParameter="{Binding Cle}".
    /// N'existe que pour donner un ICommand au clic — toute la décision de
    /// routage reste dans <see cref="NavigationDemandee"/>, jamais ici.</summary>
    public ICommand NaviguerCommand { get; }

    public AppShell()
    {
        NaviguerCommand = new RelayCommand<string>(cle =>
        {
            if (!string.IsNullOrEmpty(cle)) NavigationDemandee?.Invoke(this, cle);
        });

        OuvrirRechercheCommand = new RelayCommand(() => RechercheDemandee?.Invoke(this, EventArgs.Empty));
        RevenirCommand = new RelayCommand(() => RetourDemande?.Invoke(this, EventArgs.Empty));

        // "Voir le détail" du Flyout de synchro (Resources/Controls/
        // AppShell.axaml) réutilise NaviguerCommand plutôt qu'une 2e
        // commande : un clic dessus n'est rien d'autre qu'une navigation
        // vers "anomalies-synchronisation", exactement comme un nav-item.
        SynchroniserMaintenantCommand = new AsyncRelayCommand(SynchroniserMaintenantAsync);

        VoirMonProfilCommand = new RelayCommand(() =>
        {
            ContexteParametres.OngletInitial = "securite";
            NavigationDemandee?.Invoke(this, "parametres");
        });

        OuvrirGuideUtilisationCommand = new AsyncRelayCommand(() => ServiceModal.Instance.OuvrirAsync(new GuideUtilisationViewModel()));

        BasculerThemeCommand = new RelayCommand(() => ServiceTheme.Basculer());

        SeDeconnecterCommand = new AsyncRelayCommand(SeDeconnecterAsync);
        SeReconnecterCommand = new AsyncRelayCommand(SeReconnecterAsync);

        EtatSynchronisation.Changed += SurEtatSynchronisationChange;
        ServiceTheme.Changed += SurThemeChange;

        _ = ChargerBadgeFinancesAsync();
        _ = ChargerCompteursAsync();
        _ = MasquerStagesSiProfessionnelInactifAsync();
        MasquerElementsSansPermission();

        // Changer d'année recharge l'écran affiché, pour qu'il montre aussitôt les données de l'année choisie.
        ChoisirAnneeCommand = new RelayCommand<Guid>(id =>
        {
            var avant = AnneeActive.Selectionnee?.Id;
            try
            {
                AnneeActive.Choisir(id);
            }
            catch (Exception)
            {
                AfficherMessageAnnee("Impossible d'afficher cette année pour le moment. Réessayez.", erreur: true);
                return;
            }
            if (AnneeActive.Selectionnee is not { } choisie || choisie.Id != id)
            {
                AfficherMessageAnnee("Cette année n'est plus disponible. Choisissez-en une autre.", erreur: true);
                return;
            }
            if (choisie.Id == avant) return;
            AfficherMessageAnnee(MessageChangementAnnee(choisie), erreur: false);
            if (!string.IsNullOrEmpty(NavActif)) NavigationDemandee?.Invoke(this, NavActif);
        });
        RevenirAnneeEnCoursCommand = new RelayCommand(() =>
        {
            if (AnneeActive.ParDefaut(AnneeActive.Annees, DateTime.Today) is { } enCours) ChoisirAnneeCommand.Execute(enCours.Id);
        });
        AnneeActive.Changee += SurAnneeActiveChangee;
        _ = ChargerAnneeActiveAsync();

        InstallerMiseAJourCommand = new AsyncRelayCommand(InstallerMiseAJourAsync);
        MiseAJourAFermetureCommand = new RelayCommand(MiseAJourPoste.ProgrammerALaFermeture);
        FermerMessageAJourCommand = new RelayCommand(MiseAJourPoste.FermerMessageAJour);
        MiseAJourPoste.Changee += SurMiseAJourChangee;
        AppliquerMiseAJour();
    }

    /// <summary>Calcule le vrai badge de "Finances" (2026-10-07, audit dédié) : le
    /// nombre d'échéanciers en retard (solde restant, échéance dépassée) — remplace
    /// le "47" figé en dur qui s'affichait jusqu'ici quel que soit l'état réel des
    /// finances. Résolution DI tolérante : AppShell est parfois construit hors
    /// contexte applicatif complet (galerie de démonstration) ou hors ligne sans
    /// établissement encore configuré ; toute erreur ici doit seulement laisser le
    /// badge absent, jamais faire planter l'écran qui l'héberge.</summary>
    // Travail 11b : le calcul charge tous les échéanciers ; partagé entre les barres (une par écran) et gardé une minute,
    // au lieu d'être refait à chaque clic de menu. Hors du fil d'affichage.
    private static Task<int>? _retardsEnCours;
    private static DateTime _retardsCalculesLe;
    internal static readonly TimeSpan DureeCacheRetards = TimeSpan.FromMinutes(1);

    private static Task<int> CompterRetardsAsync()
    {
        if (_retardsEnCours is { IsFaulted: false } enCours && DateTime.UtcNow - _retardsCalculesLe < DureeCacheRetards)
            return enCours;
        _retardsCalculesLe = DateTime.UtcNow;
        var repository = ConteneurApplication.Fournisseur.GetRequiredService<IEcheancierRepository>();
        return _retardsEnCours = Task.Run(async () =>
        {
            var echeanciers = await repository.ObtenirEcheanciersAsync(CancellationToken.None);
            var maintenant = DateTime.UtcNow;
            return echeanciers.Count(e => e.Solde > 0 && e.Echeance is { } echeance && echeance < maintenant);
        });
    }

    private async Task ChargerBadgeFinancesAsync()
    {
        try
        {
            var enRetard = await CompterRetardsAsync();

            if (enRetard > 0) AppliquerBadgeFinances(enRetard.ToString());
        }
        catch
        {
            // Badge décoratif seulement : jamais bloquant pour l'écran hôte.
        }
    }

    private void AppliquerBadgeFinances(string badge) =>
        NavGroups = NavGroups
            .Select(g => new NavGroupe(g.Libelle, g.Elements.Select(e => e.Cle == "finances" ? e with { Badge = badge } : e).ToList()))
            .ToList();

    /// <summary>Retire l'item "Stages" de la sidebar si le type d'enseignement
    /// Professionnel n'est pas activé pour cet établissement (avis de
    /// l'utilisateur, 2026-10-10 — voir le commentaire sur l'item "stages" de
    /// <see cref="GroupesParDefaut"/>). Même politique tolérante que
    /// <see cref="ChargerBadgeFinancesAsync"/> : DI parfois indisponible
    /// (galerie de démonstration) ou établissement pas encore configuré,
    /// aucune erreur ici ne doit affecter l'écran hôte — l'item reste alors
    /// visible par défaut (comportement antérieur, jamais une régression
    /// pire que l'existant).</summary>
    private async Task MasquerStagesSiProfessionnelInactifAsync()
    {
        try
        {
            var repository = ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementTypeEnseignementRepository>();
            var typesActifs = await repository.ObtenirTypesEnseignementActifsAsync(CancellationToken.None);

            if (!typesActifs.Any(t => t.TypeEnseignement == TypeEnseignementApi.Professionnel))
            {
                RetirerElementNav("stages");
            }

            var profil = await ProfilEnseignement.LireAsync();
            ProfilEstProfessionnel = profil == TypeEnseignementApi.Professionnel;
            ProfilEnseignementTexte = profil switch
            {
                TypeEnseignementApi.Professionnel => "Enseignement professionnel",
                TypeEnseignementApi.General => "Enseignement général",
                _ => null,
            };
        }
        catch
        {
            // Décoratif seulement : jamais bloquant pour l'écran hôte.
        }
    }

    /// <summary>Retire "Finances"/"Utilisateurs" de la sidebar si le rôle connecté n'a aucune
    /// permission "Consulter" pertinente (2026-10-17, sous-projet 1 du masquage d'écrans
    /// sensibles par rôle — voir docs/superpowers/specs/2026-10-17-masquage-ecrans-non-admin-sous-projet-1-design.md).
    /// Synchrone, contrairement à <see cref="MasquerStagesSiProfessionnelInactifAsync"/> : la
    /// permission est déjà en mémoire (SessionUtilisateur.Permissions), aucun appel réseau.</summary>
    private void MasquerElementsSansPermission()
    {
        // Compte Enseignant (RAPPORT.md §145) : liste blanche, voir AccesEcransEnseignant.
        if (SessionUtilisateur.EstEnseignant)
        {
            NavGroups = NavGroups
                .Select(g => new NavGroupe(g.Libelle, g.Elements.Where(e => AccesEcransEnseignant.Menu.Contains(e.Cle)).ToList()))
                .Where(g => g.Elements.Count > 0)
                .ToList();
            return;
        }

        // Tout autre rôle : chaque entrée exige sa permission (RAPPORT.md §148, AccesEcrans).
        NavGroups = NavGroups
            .Select(g => new NavGroupe(g.Libelle, g.Elements.Where(e => AccesEcrans.EstAutorisee(e.Cle)).ToList()))
            .Where(g => g.Elements.Count > 0)
            .ToList();
    }

    private void RetirerElementNav(string cle) =>
        NavGroups = NavGroups
            .Select(g => new NavGroupe(g.Libelle, g.Elements.Where(e => e.Cle != cle).ToList()))
            .Where(g => g.Elements.Count > 0)
            .ToList();

    /// <summary>RAPPORT.md §78 : nombre de changements en attente d'envoi et
    /// d'éléments en quarantaine — même patron tolérant que
    /// <see cref="ChargerBadgeFinancesAsync"/> (DI parfois indisponible,
    /// jamais bloquant pour l'écran hôte). Rappelée à chaque
    /// EtatSynchronisation.Changed (<see cref="SurEtatSynchronisationChange"/>) :
    /// un cycle qui vient de tourner peut avoir vidé l'Outbox ou, au
    /// contraire, mis un nouveau changement en quarantaine.</summary>
    private async Task ChargerCompteursAsync()
    {
        try
        {
            var repository = ConteneurApplication.Fournisseur.GetRequiredService<IChangementsSortantsRepository>();

            // Travail 11b : les trois lectures hors du fil d'affichage ; seules les affectations reviennent sur lui.
            var connecte = SessionUtilisateur.UtilisateurId;
            var plusAncien = await Task.Run(() => repository.ObtenirPlusAncienEnAttenteAsync(CancellationToken.None));
            var (enAttente, autresComptes, enQuarantaine) = await Task.Run(async () => (
                await repository.ObtenirNombreEnAttenteAsync(CancellationToken.None),
                connecte is { } id ? await repository.ObtenirNombreEnAttenteAutresComptesAsync(id, CancellationToken.None) : 0,
                await repository.ObtenirEnQuarantaineAsync(CancellationToken.None)));
            NombreChangementsEnAttente = enAttente;
            ChangementsEnAttenteTexte = TexteChangementsEnAttente(NombreChangementsEnAttente, autresComptes);
            (VoyantSynchro, SynchroBloqueeTexte) = EtatVoyantSynchro(enAttente, plusAncien, DateTime.UtcNow, EtatSynchronisation.CauseDernierEchec);
            if (VoyantSynchro == "bloque" && !EstSynchroEnCours) EtatSynchroTexte = "Synchronisation bloquée · voir le détail";
            else if (VoyantSynchro == "horsligne" && !EstSynchroEnCours) EtatSynchroTexte = "Hors ligne · saisies gardées";

            NombreAnomalies = enQuarantaine.Count;
            AnomaliesTexte = NombreAnomalies switch
            {
                0 => null,
                1 => "1 anomalie nécessite votre attention",
                _ => $"{NombreAnomalies} anomalies nécessitent votre attention",
            };
            if (NombreAnomalies > 0) AppliquerBadgeAnomalies(NombreAnomalies.ToString());
        }
        catch
        {
            // Compteurs décoratifs seulement : jamais bloquants pour l'écran hôte.
        }
    }

    /// <summary>AUDIT Y11 : les saisies d'un autre compte ne partent qu'à sa reconnexion ; sans ce rappel, le compteur semble bloqué.</summary>
    public static string? TexteChangementsEnAttente(int total, int autresComptes)
    {
        var texte = total switch
        {
            0 => null,
            1 => "1 changement en attente d'envoi",
            _ => $"{total} changements en attente d'envoi",
        };
        if (texte is null || autresComptes <= 0) return texte;

        return autresComptes == 1
            ? $"{texte}, dont 1 d'un autre compte : il partira quand ce compte se reconnectera en ligne"
            : $"{texte}, dont {autresComptes} d'un autre compte : ils partiront quand ce compte se reconnectera en ligne";
    }

    private void AppliquerBadgeAnomalies(string badge) =>
        NavGroups = NavGroups
            .Select(g => new NavGroupe(g.Libelle, g.Elements.Select(e => e.Cle == "anomalies-synchronisation" ? e with { Badge = badge } : e).ToList()))
            .ToList();

    /// <summary>"Synchroniser maintenant" (RAPPORT.md §78) — passe par le
    /// même verrou que la boucle automatique (voir
    /// ServiceSynchronisationArrierePlan.ExecuterUnCycleAsync), donc jamais
    /// deux cycles en parallèle sur le même curseur. ExecuterUnCycleAsync
    /// n'y laisse déjà rien remonter sur un échec réseau — il appelle lui-même
    /// EtatSynchronisation.EnregistrerEchec() en interne — donc le seul signal
    /// de réussite/échec observable ici est EtatSynchronisation.DernierCycleReussi
    /// une fois l'appel revenu ; le catch ci-dessous couvre le reste (DI
    /// indisponible, etc.), jamais un message technique brut.
    ///
    /// ErreurSynchroManuelle préfère désormais service.DerniereErreur (2026-10-10,
    /// signalement réel) quand il existe — jusqu'ici ce message, posé par
    /// ExecuterUnCycleAsync pour un vrai diagnostic (réseau, serveur, et désormais
    /// session expirée), n'était jamais lu : cet appelant affichait toujours le même
    /// texte générique "vérifiez votre connexion", même quand la vraie cause (ex. une
    /// session expirée depuis plus de 24h) n'avait rien à voir avec le réseau. Le texte
    /// générique reste le repli pour les cas qui ne posent toujours aucun message
    /// (ex. aucune session en cache du tout — "jamais connecté").</summary>
    private async Task SynchroniserMaintenantAsync()
    {
        ErreurSynchroManuelle = null;
        SuccesSynchroManuelle = null;
        SessionSynchroExpiree = false;
        try
        {
            var service = ConteneurApplication.Fournisseur.GetRequiredService<ServiceSynchronisationArrierePlan>();
            var sortants = ConteneurApplication.Fournisseur.GetRequiredService<IChangementsSortantsRepository>();
            var avant = await Task.Run(() => sortants.ObtenirNombreEnAttenteAsync(CancellationToken.None));
            await service.SynchroniserMaintenantAsync(CancellationToken.None);

            if (EtatSynchronisation.DernierCycleReussi == false)
            {
                ErreurSynchroManuelle = service.DerniereErreur ?? "Synchronisation impossible pour le moment. Si ce poste a bien internet, le serveur est peut-être en train de démarrer : réessayez dans une ou deux minutes.";
                SessionSynchroExpiree = service.DerniereErreurEstSessionExpiree;
            }
            else
            {
                var apres = await Task.Run(() => sortants.ObtenirNombreEnAttenteAsync(CancellationToken.None));
                SuccesSynchroManuelle = MessageSynchroReussie(avant, apres);
                _ = ChargerCompteursAsync();
            }
        }
        catch (Exception ex)
        {
            ErreurSynchroManuelle = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    /// <summary>Position du menu latéral, gardée d'un écran à l'autre : l'AppShell est reconstruit à chaque navigation et son menu
    /// repartait en haut (Utilisateurs, Paramètres disparaissaient sous le clic). Remise à zéro à la déconnexion.</summary>
    public static double DefilementMenu;

    private ScrollViewer? _menu;
    private bool _menuRestaure;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_menu is not null) _menu.ScrollChanged -= SurDefilementMenu;
        _menu = e.NameScope.Find<ScrollViewer>("PART_DefilementMenu");
        _menuRestaure = false;
        if (_menu is not null) _menu.ScrollChanged += SurDefilementMenu;
    }

    private void SurDefilementMenu(object? sender, ScrollChangedEventArgs e)
    {
        if (_menu is not { } menu) return;
        if (_menuRestaure)
        {
            DefilementMenu = menu.Offset.Y;
            return;
        }
        if (menu.Extent.Height <= 0) return; // pas encore mesuré
        _menuRestaure = true;
        menu.Offset = new Vector(0, DefilementMenu); // pendant la mise en page : avant le premier rendu, rien ne saute
        // Écran ouvert autrement (Ctrl+K, ←, lien) : l'onglet actif caché défile juste assez pour se montrer.
        Dispatcher.UIThread.Post(() => menu.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Classes.Contains("actif"))?.BringIntoView(),
            DispatcherPriority.Loaded);
    }

    /// <summary>Désabonnement obligatoire : une nouvelle instance d'AppShell
    /// est créée à chaque navigation (voir le commentaire de tête de la
    /// classe) — sans ce désabonnement, EtatSynchronisation.Changed
    /// référencerait indéfiniment toutes les instances jamais affichées
    /// depuis le démarrage de l'application, une fuite mémoire réelle sur une
    /// session longue.</summary>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        EtatSynchronisation.Changed -= SurEtatSynchronisationChange;
        ServiceTheme.Changed -= SurThemeChange;
        AnneeActive.Changee -= SurAnneeActiveChangee;
        MiseAJourPoste.Changee -= SurMiseAJourChangee;
    }

    /// <summary>EtatSynchronisation.Changed peut être levé depuis le thread
    /// du cycle de synchro, pas forcément le thread UI (en pratique, il
    /// tourne aujourd'hui sur le contexte de synchronisation capturé par
    /// ServiceSynchronisationArrierePlan.Demarrer(), appelé depuis le thread
    /// UI — mais c'est un détail d'implémentation fragile, pas une garantie :
    /// trouvé en écrivant RAPPORT.md §78, un appel direct à
    /// SynchroniserMaintenantAsync depuis un contexte sans thread UI capturé
    /// plante sur le SetAndRaise ci-dessous si on ne repasse pas par
    /// Dispatcher.UIThread). CheckAccess() évite un Post asynchrone inutile
    /// dans le cas normal (déjà sur le thread UI).</summary>
    private void SurEtatSynchronisationChange(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            AppliquerEtatSynchronisation();
        }
        else
        {
            Dispatcher.UIThread.Post(AppliquerEtatSynchronisation);
        }
    }

    private void AppliquerEtatSynchronisation()
    {
        if (!CheckAccess()) return; // coquille d'un autre fil (tests successifs) : pas la nôtre à mettre à jour
        EstSynchroEnCours = EtatSynchronisation.EstEnCours;
        EstSynchroDisponible = !EtatSynchronisation.EstEnCours;
        EtatSynchroIcone = DeterminerIcone(EtatSynchronisation.DernierCycleReussi, EtatSynchronisation.EstEnCours);
        EtatSynchroTexte = DeterminerTexte(EtatSynchronisation.DernierCycleReussi, EtatSynchronisation.DerniereSynchroReussieLe, EtatSynchronisation.EstEnCours);
        SessionSynchroExpiree = EtatSynchronisation.CauseDernierEchec == CauseEchecSynchro.Session; // « Se reconnecter » sans devoir d'abord cliquer « Synchroniser maintenant »
        _ = ChargerCompteursAsync();
    }

    /// <summary>Même préoccupation que <see cref="SurEtatSynchronisationChange"/> :
    /// ServiceTheme.Changed peut en théorie être levé par n'importe quel
    /// appelant de ServiceTheme.Definir, pas garanti sur le thread UI — même
    /// parade par prudence, même si en pratique les deux seules sources
    /// (ce badge et Paramètres &gt; Apparence) sont toujours des clics.</summary>
    private void SurThemeChange(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            AppliquerTheme();
        }
        else
        {
            Dispatcher.UIThread.Post(AppliquerTheme);
        }
    }

    private void AppliquerTheme()
    {
        var estSombre = ServiceTheme.EstSombreActuellement();
        EstThemeSombre = estSombre;
        LibelleBasculeTheme = DeterminerLibelleBasculeTheme(estSombre);
        IconeBasculeTheme = DeterminerIconeBasculeTheme(estSombre);
    }

    private static string DeterminerLibelleBasculeTheme(bool estSombre) => estSombre ? "Thème clair" : "Thème sombre";

    private static string DeterminerIconeBasculeTheme(bool estSombre) => estSombre ? "IconSun" : "IconMoon";

    private static string CalculerNomAffiche() => SessionUtilisateur.NomComplet ?? "Utilisateur";

    /// <summary>Null si personne n'est connecté (écrans de démonstration hors
    /// session) — masque la 2e ligne du badge plutôt que d'inventer un rôle,
    /// voir Resources/Controls/AppShell.axaml. "Aucun rôle" reprend le même
    /// libellé que UtilisateurLigne.RoleAffiche (Utilisateurs) pour un
    /// utilisateur connecté sans rôle attribué.</summary>
    private static string? CalculerRoleAffiche() => SessionUtilisateur.EstConnecte ? SessionUtilisateur.RoleAffiche ?? "Aucun rôle" : null;

    /// <summary>Deux premières initiales (prénom + nom) à partir du nom
    /// complet, en MAJUSCULES — "?" si personne n'est connecté/le nom est
    /// vide, jamais une chaîne vide dans l'avatar.</summary>
    private static string CalculerInitiales()
    {
        var nom = SessionUtilisateur.NomComplet;
        if (string.IsNullOrWhiteSpace(nom)) return "?";

        var mots = nom.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return mots.Length switch
        {
            0 => "?",
            1 => mots[0][..1].ToUpperInvariant(),
            _ => (mots[0][..1] + mots[^1][..1]).ToUpperInvariant(),
        };
    }

    /// <summary>"Se déconnecter" (RAPPORT.md) : confirmation obligatoire (action
    /// peu fréquente mais coûteuse à déclencher par erreur), puis nettoyage
    /// 100% local — jamais d'appel réseau (le jeton JWT expire de lui-même
    /// côté serveur, rien à révoquer explicitement ici) — respecte donc le
    /// mode hors-ligne : une déconnexion reste possible sans réseau.</summary>
    private async Task SeDeconnecterAsync()
    {
        // Confirmation + nettoyage : définis une seule fois (ServiceDeconnexion), l'onglet « Compte et sécurité » propose le même geste (RAPPORT.md §102).
        var confirme = await ServiceDeconnexion.DemanderAsync();

        if (confirme)
        {
            NavigationDemandee?.Invoke(this, "deconnexion");
        }
    }

    /// <summary>Voir <see cref="SeReconnecterCommand"/> : même nettoyage que
    /// <see cref="SeDeconnecterAsync"/>, sans confirmation.</summary>
    private Task SeReconnecterAsync()
    {
        ServiceDeconnexion.Nettoyer();
        NavigationDemandee?.Invoke(this, "deconnexion");
        return Task.CompletedTask;
    }

    private static string DeterminerIcone(bool? dernierCycleReussi, bool estEnCours) =>
        estEnCours ? "IconSync" : dernierCycleReussi == true ? "IconCloudCheck" : "IconCloudOff";

    private static string DeterminerTexte(bool? dernierCycleReussi, DateTime? derniereSynchroReussieLe, bool estEnCours)
    {
        if (estEnCours) return "Synchronisation en cours…";

        return dernierCycleReussi switch
        {
            true => $"Synchronisé à {derniereSynchroReussieLe!.Value.ToLocalTime():HH:mm}",
            // Jeton expiré (8 h) : rien ne repart tant qu'on ne se reconnecte pas, « Hors ligne » laissait attendre le réseau pour rien.
            false when EtatSynchronisation.CauseDernierEchec == CauseEchecSynchro.Session => "Session expirée · reconnectez-vous",
            false => "Hors ligne · vos données sont en sécurité",
            null => "Jamais synchronisé",
        };
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == NavGroupsProperty || change.Property == NavActifProperty)
        {
            NavGroupsAffiches = ProjeterGroupes(NavGroups, NavActif);
        }
        else if (change.Property == BoundsProperty)
        {
            AppliquerRepliSidebar(Bounds.Width <= SeuilRepliLargeur);
        }
    }

    private void AppliquerRepliSidebar(bool replie)
    {
        if (replie == EstReplie) return;

        EstReplie = replie;
        SidebarLargeur = new GridLength(ObtenirLargeurResource(
            replie ? "SidebarWCollapsed" : "SidebarW",
            replie ? 72 : 200));
    }

    /// <summary>Même résolution que RessourceEnGridLength/RessourceEnLargeur
    /// (Converters/RessourceConverters.cs), dupliquée ici plutôt que
    /// réutilisée : ces convertisseurs lisent leur clé depuis le binding
    /// (ConverterParameter ou value), jamais depuis un champ qui change dans
    /// le temps comme <see cref="EstReplie"/> — pas le bon outil pour une
    /// clé qui doit changer après la résolution initiale du gabarit.</summary>
    private static double ObtenirLargeurResource(string cle, double repli) =>
        Application.Current is { } app && app.TryGetResource(cle, app.ActualThemeVariant, out var v) && v is double d
            ? d
            : repli;

    private static IReadOnlyList<NavGroupeAffiche> ProjeterGroupes(IReadOnlyList<NavGroupe> groupes, string? actif)
        => groupes
            .Select(g => new NavGroupeAffiche(
                g.Libelle,
                g.Elements.Select(e => new NavElementAffiche(e.Cle, e.Libelle, e.IconeCle, e.Badge, e.Cle == actif)).ToList()))
            .ToList();
}

/// <summary>Travail 17a : une ligne du menu des années.</summary>
public sealed record ChoixAnnee(Guid Id, string Libelle, string Statut, string StatutTexte, bool EstSelectionnee)
{
    public bool EstEnCours => Statut == "EnCours";
    public bool EstCloturee => Statut == "Cloturee";
    public bool EstEnPreparation => Statut == "EnPreparation";
}
