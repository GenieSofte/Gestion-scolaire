using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

namespace GenieSoft.Client.Views.Documents;

/// <summary>Le champ de la douchette prend le focus à l'ouverture et le reprend après chaque vérification : scanner une carte, puis la suivante, sans
/// toucher la souris.</summary>
public partial class VerificationCarteView : UserControl
{
    public VerificationCarteView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        var champ = this.FindControl<TextBox>("ChampQr");
        if (champ is null) return;
        Dispatcher.UIThread.Post(() => champ.Focus());
        champ.KeyUp += (_, args) =>
        {
            if (args.Key == Avalonia.Input.Key.Enter) Dispatcher.UIThread.Post(() => champ.Focus());
        };
    }
}
