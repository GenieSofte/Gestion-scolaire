using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Metadata;

namespace GenieSoft.Client.Controls;

/// <summary>
/// La coquille dédiée aux portails parent/élève (portail.css:1-8, commentaire
/// de tête : shell volontairement distinct de l'AppShell admin — aucune
/// sidebar Élèves/Enseignants/Finances-admin/Utilisateurs/Paramètres, ces
/// menus n'ayant aucun sens pour ce public. Le besoin source insiste
/// explicitement sur un accès simple pour parents/élèves — faible
/// pénétration internet, usage mobile dominant — d'où une coquille réduite à
/// une seule barre du haut, imitant <see cref="AppShell"/> (même principe
/// <see cref="Content"/>) en BEAUCOUP plus simple : pas de navigation
/// latérale, pas de groupes, pas d'événement de navigation.
///
/// Gabarit (Resources/Controls/PortalShell.axaml, portail.css:9-38) :
/// Border MaxWidth=720 centré horizontalement enveloppant un DockPanel —
/// barre du haut en DockPanel.Dock="Top", le reste (ScrollViewer +
/// ContentPresenter) occupe le reste de la hauteur disponible.
///
/// Partagé par PortailParentView et PortailEleveView dès sa création — 2
/// consommateurs, comme portail.css lui-même le documente à son commentaire
/// de tête ("Partagé par portail-parent.html et portail-eleve.html").
///
/// PAS DE PIED DE PAGE : le texte de bas de page (portail-parent.html:
/// 190-192, portail-eleve.html:172-174) diffère par écran et vit dans
/// chaque vue appelante, jamais dans ce contrôle.
/// </summary>
public class PortalShell : TemplatedControl
{
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<PortalShell, object?>(nameof(Content));

    /// <summary>Nom affiché dans le sélecteur d'enfant du parent
    /// (portail-parent.html:21, ex. "Aminata Souleymane"). Null (valeur par
    /// défaut) -> la zone du sélecteur ne s'affiche pas du tout : c'est le
    /// cas du portail élève, qui n'a pas ce bloc (portail-eleve.html:14-22,
    /// pas de portal-switcher-wrap — un élève n'a qu'un seul "enfant",
    /// lui-même).</summary>
    public static readonly StyledProperty<string?> NomEnfantProperty =
        AvaloniaProperty.Register<PortalShell, string?>(nameof(NomEnfant));

    /// <summary>Initiales affichées dans l'avatar du sélecteur d'enfant
    /// (portail-parent.html:20, "AS") — sans effet si <see cref="NomEnfant"/>
    /// est null.</summary>
    public static readonly StyledProperty<string?> InitialesEnfantProperty =
        AvaloniaProperty.Register<PortalShell, string?>(nameof(InitialesEnfant));

    /// <summary>Contenu de la page hôte, affiché sous la barre du haut.</summary>
    [Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public string? NomEnfant
    {
        get => GetValue(NomEnfantProperty);
        set => SetValue(NomEnfantProperty, value);
    }

    public string? InitialesEnfant
    {
        get => GetValue(InitialesEnfantProperty);
        set => SetValue(InitialesEnfantProperty, value);
    }
}
