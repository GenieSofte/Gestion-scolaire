using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Notes;

namespace GenieSoft.Client.Views.Notes;

/// <summary>Code-behind limité à la mesure et au clavier (RAPPORT.md §110) : sous 760 px les sélecteurs s'empilent, les lignes de saisie passent en cartes et la barre d'actions se range sur deux lignes
/// (même seuil que les fiches Élève et Enseignant) ; « Entrée » dans un champ de note passe à l'élève suivant ; l'état de la synchronisation est relu pour dire AVANT le clic que la génération des bulletins
/// demande une connexion.</summary>
public partial class NotesView : UserControl
{
    internal const double LargeurCompacteMax = 760;

    public NotesView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => MettreAJourModes(e.NewSize.Width);
        AddHandler(KeyDownEvent, SurToucheEnfoncee, RoutingStrategies.Tunnel);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        EtatSynchronisation.Changed += SurEtatSynchronisationChange;
        (DataContext as NotesViewModel)?.ActualiserConnexion();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        EtatSynchronisation.Changed -= SurEtatSynchronisationChange;
        base.OnDetachedFromVisualTree(e);
    }

    private void SurEtatSynchronisationChange(object? expediteur, EventArgs e) =>
        Dispatcher.UIThread.Post(() => (DataContext as NotesViewModel)?.ActualiserConnexion());

    private void MettreAJourModes(double largeur)
    {
        if (DataContext is NotesViewModel viewModel && largeur > 0)
        {
            viewModel.EstCompact = largeur < LargeurCompacteMax;
        }
    }

    /// <summary>« Entrée » dans un champ de note : le focus descend à l'élève suivant (saisie d'une classe entière au clavier).</summary>
    private void SurToucheEnfoncee(object? expediteur, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.Source is TextBox champ && champ.Classes.Contains("champ-note"))
        {
            e.Handled = TopLevel.GetTopLevel(this)?.FocusManager?.TryMoveFocus(NavigationDirection.Down) == true;
        }
    }
}
