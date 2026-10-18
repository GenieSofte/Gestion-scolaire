using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Modals;

public partial class ConfirmerModificationsNotesView : UserControl
{
    public ConfirmerModificationsNotesView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
