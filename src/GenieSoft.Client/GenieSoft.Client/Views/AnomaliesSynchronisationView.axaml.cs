using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views;

public partial class AnomaliesSynchronisationView : UserControl
{
    public AnomaliesSynchronisationView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
