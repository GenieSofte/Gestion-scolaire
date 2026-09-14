using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.JournalAudit;

namespace GenieSoft.Client.Views.JournalAudit;

public partial class JournalAuditView : UserControl
{
    public JournalAuditView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Les 3 chips (journal-audit.html:110-112). Chip.Retire est un
    /// évènement .NET ordinaire (Controls/Chip.cs), pas un ICommand : le
    /// relais vers JournalAuditViewModel.Retirer*Command se fait donc ici,
    /// même patron qu'UtilisateursListeView.axaml.cs.</summary>
    private void SurRetraitFiltreUtilisateur(object? sender, RoutedEventArgs e)
        => (DataContext as JournalAuditViewModel)?.RetirerFiltreUtilisateurCommand.Execute(null);

    private void SurRetraitFiltreTypeAction(object? sender, RoutedEventArgs e)
        => (DataContext as JournalAuditViewModel)?.RetirerFiltreTypeActionCommand.Execute(null);

    private void SurRetraitFiltreDate(object? sender, RoutedEventArgs e)
        => (DataContext as JournalAuditViewModel)?.RetirerFiltreDateCommand.Execute(null);
}
