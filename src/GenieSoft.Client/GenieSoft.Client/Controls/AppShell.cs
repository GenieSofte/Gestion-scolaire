using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Metadata;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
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
/// HORS PÉRIMÈTRE (voir le rapport de tâche pour le détail) : repli de la
/// sidebar (is-sidebar-collapsed), tiroir mobile (.drawer-scrim,
/// .mobile-topbar), palette de commandes réelle derrière .sidebar-search,
/// vrai changement de thème depuis le menu du pied de sidebar.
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
            // StageViewModel), jamais côté sidebar — l'onglet reste visible
            // pour tout établissement, avec un état vide explicite s'il n'a
            // aucune classe professionnelle.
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

    private IReadOnlyList<NavGroupeAffiche> _navGroupsAffiches = ProjeterGroupes(GroupesParDefaut, null);

    private string _etatSynchroIcone = DeterminerIcone(EtatSynchronisation.DernierCycleReussi);
    private string _etatSynchroTexte = DeterminerTexte(EtatSynchronisation.DernierCycleReussi, EtatSynchronisation.DerniereSynchroReussieLe);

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

    /// <summary>Levé quand un nav-item est cliqué, avec sa Cle. Point
    /// d'extension pour la vraie navigation (voir le commentaire de tête de
    /// la classe) — AppShell ne s'y abonne jamais lui-même.</summary>
    public event EventHandler<string>? NavigationDemandee;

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

        EtatSynchronisation.Changed += SurEtatSynchronisationChange;

        _ = ChargerBadgeFinancesAsync();
    }

    /// <summary>Calcule le vrai badge de "Finances" (2026-10-07, audit dédié) : le
    /// nombre d'échéanciers en retard (solde restant, échéance dépassée) — remplace
    /// le "47" figé en dur qui s'affichait jusqu'ici quel que soit l'état réel des
    /// finances. Résolution DI tolérante : AppShell est parfois construit hors
    /// contexte applicatif complet (galerie de démonstration) ou hors ligne sans
    /// établissement encore configuré ; toute erreur ici doit seulement laisser le
    /// badge absent, jamais faire planter l'écran qui l'héberge.</summary>
    private async Task ChargerBadgeFinancesAsync()
    {
        try
        {
            var repository = ConteneurApplication.Fournisseur.GetRequiredService<IEcheancierRepository>();
            var echeanciers = await repository.ObtenirEcheanciersAsync(CancellationToken.None);
            var maintenant = DateTime.UtcNow;
            var enRetard = echeanciers.Count(e => e.Solde > 0 && e.Echeance is { } echeance && echeance < maintenant);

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
    }

    private void SurEtatSynchronisationChange(object? sender, EventArgs e)
    {
        EtatSynchroIcone = DeterminerIcone(EtatSynchronisation.DernierCycleReussi);
        EtatSynchroTexte = DeterminerTexte(EtatSynchronisation.DernierCycleReussi, EtatSynchronisation.DerniereSynchroReussieLe);
    }

    private static string DeterminerIcone(bool? dernierCycleReussi) =>
        dernierCycleReussi == true ? "IconCloudCheck" : "IconCloudOff";

    private static string DeterminerTexte(bool? dernierCycleReussi, DateTime? derniereSynchroReussieLe) => dernierCycleReussi switch
    {
        true => $"Synchronisé à {derniereSynchroReussieLe!.Value.ToLocalTime():HH:mm}",
        false => "Hors ligne · vos données sont en sécurité",
        null => "Jamais synchronisé",
    };

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == NavGroupsProperty || change.Property == NavActifProperty)
        {
            NavGroupsAffiches = ProjeterGroupes(NavGroups, NavActif);
        }
    }

    private static IReadOnlyList<NavGroupeAffiche> ProjeterGroupes(IReadOnlyList<NavGroupe> groupes, string? actif)
        => groupes
            .Select(g => new NavGroupeAffiche(
                g.Libelle,
                g.Elements.Select(e => new NavElementAffiche(e.Cle, e.Libelle, e.IconeCle, e.Badge, e.Cle == actif)).ToList()))
            .ToList();
}
