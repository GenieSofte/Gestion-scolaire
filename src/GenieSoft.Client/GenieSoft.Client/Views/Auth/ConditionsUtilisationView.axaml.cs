using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Auth;

public partial class ConditionsUtilisationView : UserControl
{
    /// <summary>En dessous de cette largeur (téléphone, petite tablette), les marges extérieures se resserrent pour laisser la place au texte.</summary>
    public const double LargeurEtroite = 640;

    public ConditionsUtilisationView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (this.FindControl<Grid>("Colonne") is { } colonne)
            colonne.Margin = e.NewSize.Width < LargeurEtroite ? new Thickness(16, 16) : new Thickness(32, 24);
    }
}
