using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Metadata;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Étiquette retirable (design-system.css:342-350) : un libellé teinté sauge
/// suivi d'une croix optionnelle. La croix (Resources/Controls/Badge.axaml,
/// bouton nommé "PART_Retirer") n'est visible que si <see cref="IsRemovable"/>
/// vaut vrai — un chip purement décoratif (étiquette de matière, par
/// exemple) n'en a pas besoin ; cliquer dessus lève <see cref="Retire"/>
/// plutôt que de retirer quoi que ce soit lui-même : c'est décoratif tant
/// que rien ne s'y abonne, l'appelant décide de ce que "retirer" signifie
/// (enlever une ligne de liste, désélectionner un filtre, etc).
/// </summary>
public class Chip : TemplatedControl
{
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<Chip, object?>(nameof(Content));

    public static readonly StyledProperty<bool> IsRemovableProperty =
        AvaloniaProperty.Register<Chip, bool>(nameof(IsRemovable));

    private Button? _boutonRetirer;

    [Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public bool IsRemovable
    {
        get => GetValue(IsRemovableProperty);
        set => SetValue(IsRemovableProperty, value);
    }

    /// <summary>Levé quand on clique la croix. Ne retire rien par lui-même.</summary>
    public event EventHandler<RoutedEventArgs>? Retire;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_boutonRetirer is not null)
        {
            _boutonRetirer.Click -= SurClicRetirer;
        }

        _boutonRetirer = e.NameScope.Find<Button>("PART_Retirer");

        if (_boutonRetirer is not null)
        {
            _boutonRetirer.Click += SurClicRetirer;
        }
    }

    private void SurClicRetirer(object? sender, RoutedEventArgs e) => Retire?.Invoke(this, e);
}
