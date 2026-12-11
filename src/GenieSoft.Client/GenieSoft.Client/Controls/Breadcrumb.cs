using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;

namespace GenieSoft.Client.Controls;

/// <summary>Un maillon du fil d'Ariane. <see cref="EstCourant"/> distingue le
/// maillon qui représente l'écran affiché (non cliquable, InkBrush/
/// WeightMedium) des autres (cliquables, InkMutedBrush, survol Sage600Brush)
/// — design-system.css:203-207.</summary>
public sealed record BreadcrumbItem(string Texte, bool EstCourant);

/// <summary>
/// Fil d'Ariane (design-system.css:203-207) : une rangée de maillons séparés
/// par un chevron, un maillon de MOINS de séparateur que de maillons — 3
/// maillons produisent 2 séparateurs, jamais 3. La construction se fait en
/// code plutôt qu'en un ItemsControl à gabarit polymorphe : aucun des deux
/// éléments visuels (maillon, séparateur) n'a de raison de devenir une classe
/// publique juste pour porter un DataTemplate, et le nombre de séparateurs
/// (n-1, jamais n) est plus simple à poser par une boucle explicite que par
/// un IValueConverter qui matérialiserait une séquence intercalée.
/// </summary>
public class Breadcrumb : TemplatedControl
{
    public static readonly StyledProperty<IEnumerable<BreadcrumbItem>?> ItemsProperty =
        AvaloniaProperty.Register<Breadcrumb, IEnumerable<BreadcrumbItem>?>(nameof(Items));

    /// <summary>Exécutée au clic d'un maillon non courant, avec ce maillon en paramètre : relie le fil à la commande Retour de l'écran sans code-behind.</summary>
    public static readonly StyledProperty<System.Windows.Input.ICommand?> CommandeProperty =
        AvaloniaProperty.Register<Breadcrumb, System.Windows.Input.ICommand?>(nameof(Commande));

    private StackPanel? _hote;

    public System.Windows.Input.ICommand? Commande
    {
        get => GetValue(CommandeProperty);
        set => SetValue(CommandeProperty, value);
    }

    public IEnumerable<BreadcrumbItem>? Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    /// <summary>Levé quand un maillon NON courant (classe "lien", déjà stylé
    /// comme cliquable au survol) est cliqué — jamais pour le maillon
    /// courant. Ajouté sans toucher aux 17 écrans existants qui posent déjà
    /// Breadcrumb.Items : un évènement en plus ne change rien pour qui ne
    /// s'y abonne pas.</summary>
    public event EventHandler<BreadcrumbItem>? MaillonClique;

    static Breadcrumb()
    {
        ItemsProperty.Changed.AddClassHandler<Breadcrumb>((fil, _) => fil.Reconstruire());
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _hote = e.NameScope.Find<StackPanel>("PART_Hote");
        Reconstruire();
    }

    private void Reconstruire()
    {
        if (_hote is null)
        {
            return;
        }

        _hote.Children.Clear();

        var maillons = Items?.ToList() ?? new List<BreadcrumbItem>();
        for (var i = 0; i < maillons.Count; i++)
        {
            _hote.Children.Add(CreerMaillon(maillons[i], this));

            // n-1 séparateurs pour n maillons : jamais un après le dernier.
            if (i < maillons.Count - 1)
            {
                _hote.Children.Add(CreerSeparateur());
            }
        }
    }

    private static Border CreerMaillon(BreadcrumbItem maillon, Breadcrumb proprietaire)
    {
        var texte = new TextBlock
        {
            Text = maillon.Texte,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var enveloppe = new Border
        {
            Background = Brushes.Transparent,
            Child = texte,
            Cursor = maillon.EstCourant ? Cursor.Default : new Cursor(StandardCursorType.Hand),
        };
        enveloppe.Classes.Add(maillon.EstCourant ? "courant" : "lien");

        if (!maillon.EstCourant)
        {
            enveloppe.PointerPressed += (_, _) =>
            {
                proprietaire.MaillonClique?.Invoke(proprietaire, maillon);
                if (proprietaire.Commande is { } commande && commande.CanExecute(maillon))
                {
                    commande.Execute(maillon);
                }
            };
        }

        return enveloppe;
    }

    private static Icon CreerSeparateur()
    {
        var separateur = new Icon();
        separateur.Bind(Icon.DataProperty, new DynamicResourceExtension("IconChevronRight"));
        separateur.Bind(Icon.SizeProperty, new DynamicResourceExtension("IconXs"));
        separateur.Bind(TemplatedControl.ForegroundProperty, new DynamicResourceExtension("InkFaintBrush"));
        return separateur;
    }
}
