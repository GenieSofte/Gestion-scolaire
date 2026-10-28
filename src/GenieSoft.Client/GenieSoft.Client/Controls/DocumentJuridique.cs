using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.Controls;

/// <summary>Affiche un document légal découpé par <see cref="TexteJuridique"/> : sections, sous-sections, paragraphes, puces et listes numérotées,
/// avec les classes de texte du thème (section-title, card-title, body) — de simples TextBlock, seuls visés par ces styles.</summary>
public sealed class DocumentJuridique : StackPanel
{
    public static readonly StyledProperty<IReadOnlyList<BlocJuridique>?> BlocsProperty =
        AvaloniaProperty.Register<DocumentJuridique, IReadOnlyList<BlocJuridique>?>(nameof(Blocs));

    static DocumentJuridique()
    {
        BlocsProperty.Changed.AddClassHandler<DocumentJuridique>((controle, _) => controle.Construire());
    }

    public DocumentJuridique() => Spacing = 10;

    public IReadOnlyList<BlocJuridique>? Blocs
    {
        get => GetValue(BlocsProperty);
        set => SetValue(BlocsProperty, value);
    }

    private void Construire()
    {
        Children.Clear();
        if (Blocs is null) return;

        foreach (var bloc in Blocs)
        {
            Children.Add(bloc.Type switch
            {
                TypeBlocJuridique.Titre => Texte(bloc, "section-title"),
                TypeBlocJuridique.Section => Section(bloc),
                TypeBlocJuridique.SousSection => SousSection(bloc),
                TypeBlocJuridique.Puce => Element("•", bloc),
                TypeBlocJuridique.Numero => Element(bloc.Marqueur ?? string.Empty, bloc),
                _ => Texte(bloc, "body"),
            });
        }
    }

    private static Control Section(BlocJuridique bloc)
    {
        var titre = Texte(bloc, "card-title");
        titre.Margin = new Thickness(0, 12, 0, 0);
        return titre;
    }

    private static Control SousSection(BlocJuridique bloc)
    {
        var titre = Texte(bloc, "body");
        titre.FontWeight = FontWeight.SemiBold;
        titre.Margin = new Thickness(0, 8, 0, 0);
        return titre;
    }

    private static Control Element(string marqueur, BlocJuridique bloc)
    {
        var grille = new Grid { ColumnDefinitions = new ColumnDefinitions("24,*") };
        var puce = new TextBlock { Text = marqueur, HorizontalAlignment = HorizontalAlignment.Left };
        puce.Classes.Add("body");
        var texte = Texte(bloc, "body");
        Grid.SetColumn(texte, 1);
        grille.Children.Add(puce);
        grille.Children.Add(texte);
        return grille;
    }

    private static TextBlock Texte(BlocJuridique bloc, string classe)
    {
        var texte = new TextBlock { TextWrapping = TextWrapping.Wrap, Inlines = [] };
        texte.Classes.Add(classe);
        foreach (var segment in bloc.Segments)
        {
            texte.Inlines.Add(segment.Gras
                ? new Run(segment.Texte) { FontWeight = FontWeight.SemiBold }
                : new Run(segment.Texte));
        }

        return texte;
    }
}
