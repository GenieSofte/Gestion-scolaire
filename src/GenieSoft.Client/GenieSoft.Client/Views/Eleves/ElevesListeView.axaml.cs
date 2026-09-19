using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Eleves;

public partial class ElevesListeView : UserControl
{
    public ElevesListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
