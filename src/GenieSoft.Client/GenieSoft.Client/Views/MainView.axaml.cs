using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;

namespace GenieSoft.Client.Views;

public partial class MainView : UserControl
{
    private readonly DispatcherTimer _controleInactivite = new() { Interval = TimeSpan.FromSeconds(15) };
    private TopLevel? _fenetre;

    public MainView()
    {
        InitializeComponent();

        _controleInactivite.Tick += (_, _) => (DataContext as MainViewModel)?.VerifierInactivite();
    }

    private void SurGeste(object? sender, RoutedEventArgs e) => (DataContext as MainViewModel)?.SignalerActivite();

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // AUDIT S-2 : sur la fenêtre, car sans champ actif la frappe s'arrête à elle ; en tunnel et même déjà traités, car un champ ou un
        // bouton qui consomme le geste compte comme une activité.
        _fenetre = TopLevel.GetTopLevel(this);
        _fenetre?.AddHandler(KeyDownEvent, SurGeste, RoutingStrategies.Tunnel, handledEventsToo: true);
        _fenetre?.AddHandler(PointerPressedEvent, SurGeste, RoutingStrategies.Tunnel, handledEventsToo: true);
        _fenetre?.AddHandler(PointerMovedEvent, SurGeste, RoutingStrategies.Tunnel, handledEventsToo: true);
        _fenetre?.AddHandler(PointerWheelChangedEvent, SurGeste, RoutingStrategies.Tunnel, handledEventsToo: true);
        _controleInactivite.Start();
        // Reliée seulement à l'affichage : une vue retirée ne doit plus suivre la liste partagée (fuite, et accès depuis un autre fil).
        Notifications.ItemsSource = ServiceNotifications.Instance.Actives;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _controleInactivite.Stop();
        Notifications.ItemsSource = null;
        _fenetre?.RemoveHandler(KeyDownEvent, SurGeste);
        _fenetre?.RemoveHandler(PointerPressedEvent, SurGeste);
        _fenetre?.RemoveHandler(PointerMovedEvent, SurGeste);
        _fenetre?.RemoveHandler(PointerWheelChangedEvent, SurGeste);
        _fenetre = null;
        base.OnDetachedFromVisualTree(e);
    }
}
