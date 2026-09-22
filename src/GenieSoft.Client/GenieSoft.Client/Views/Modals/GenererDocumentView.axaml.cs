using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Modals;

public partial class GenererDocumentView : UserControl
{
    public GenererDocumentView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
