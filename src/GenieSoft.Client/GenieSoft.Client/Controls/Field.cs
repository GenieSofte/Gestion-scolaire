using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Metadata;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Habillage d'un champ de saisie : libellé, marque d'obligation, contenu,
/// puis texte d'aide OU message d'erreur — jamais les deux, comme dans la
/// maquette. Le contenu est n'importe quel contrôle de saisie.
/// </summary>
public class Field : TemplatedControl
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<Field, string?>(nameof(Label));

    public static readonly StyledProperty<string?> HelpProperty =
        AvaloniaProperty.Register<Field, string?>(nameof(Help));

    public static readonly StyledProperty<string?> ErrorProperty =
        AvaloniaProperty.Register<Field, string?>(nameof(Error));

    public static readonly StyledProperty<bool> IsRequiredProperty =
        AvaloniaProperty.Register<Field, bool>(nameof(IsRequired));

    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<Field, object?>(nameof(Content));

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string? Help
    {
        get => GetValue(HelpProperty);
        set => SetValue(HelpProperty, value);
    }

    /// <summary>Message d'erreur. Non nul, il masque <see cref="Help"/>.</summary>
    public string? Error
    {
        get => GetValue(ErrorProperty);
        set => SetValue(ErrorProperty, value);
    }

    public bool IsRequired
    {
        get => GetValue(IsRequiredProperty);
        set => SetValue(IsRequiredProperty, value);
    }

    [Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>
    /// Vrai dès qu'un message d'erreur est présent. Sert à la fois à masquer
    /// l'aide et à poser la classe qui rougit la bordure du champ.
    /// </summary>
    public bool EstEnErreur => !string.IsNullOrWhiteSpace(Error);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ErrorProperty)
        {
            PseudoClasses.Set(":erreur", EstEnErreur);
        }
    }
}
