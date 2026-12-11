using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.Services;

/// <summary>Une notification flottante : succès (disparaît seule) ou échec (reste, avec « Réessayer » si l'action peut être relancée).</summary>
public sealed partial class Notification : ObservableObject
{
    private readonly ServiceNotifications _service;
    private readonly Func<Task>? _reessayer;
    private readonly Func<Task>? _annuler;

    internal Notification(ServiceNotifications service, string message, bool estErreur, Func<Task>? reessayer, Func<Task>? annuler = null)
    {
        _annuler = annuler;
        _service = service;
        Message = message;
        EstErreur = estErreur;
        _reessayer = reessayer;
    }

    public string Message { get; }
    public bool EstErreur { get; }
    public bool EstSucces => !EstErreur;
    public bool PeutReessayer => _reessayer is not null;
    public bool PeutAnnuler => _annuler is not null;

    /// <summary>« Annuler » d'un archivage : un échec du retour en arrière s'affiche à son tour, jamais en silence.</summary>
    [RelayCommand]
    private async Task AnnulerAsync()
    {
        _service.Retirer(this);
        if (_annuler is null) return;
        try { await _annuler(); }
        catch (Exception ex) { _service.Echec(ex); }
    }

    [RelayCommand]
    private void Fermer() => _service.Retirer(this);

    [RelayCommand]
    private async Task ReessayerAsync()
    {
        _service.Retirer(this);
        if (_reessayer is not null) await _reessayer();
    }
}

/// <summary>Notifications de toute l'application, affichées par MainView : même singleton statique que <see cref="ServiceModal"/>.</summary>
public sealed class ServiceNotifications
{
    public static ServiceNotifications Instance { get; } = new();

    /// <summary>Au-delà, la plus ancienne part : l'écran ne se couvre jamais de messages.</summary>
    private const int Maximum = 3;

    public TimeSpan DureeSucces { get; set; } = TimeSpan.FromSeconds(4);

    public ObservableCollection<Notification> Actives { get; } = [];

    public TimeSpan DureeAnnulation { get; set; } = TimeSpan.FromSeconds(8);

    /// <summary>Succès avec « Annuler » (archivage) : reste 8 s pour laisser le temps de revenir en arrière.</summary>
    public Notification Succes(string message, Func<Task>? annuler = null)
    {
        var notification = Ajouter(new Notification(this, message, false, null, annuler));
        _ = Task.Delay(annuler is null ? DureeSucces : DureeAnnulation).ContinueWith(_ => Retirer(notification), TaskScheduler.Default);
        return notification;
    }

    public Notification Echec(string message, Func<Task>? reessayer = null) =>
        Ajouter(new Notification(this, message, true, reessayer));

    /// <summary>Message humain via <see cref="TraducteurErreurs"/>, jamais de détail technique.</summary>
    public Notification Echec(Exception exception, Func<Task>? reessayer = null) =>
        Echec(TraducteurErreurs.VersMessageHumain(exception), reessayer);

    public void Retirer(Notification notification) => SurFilInterface(() => Actives.Remove(notification));

    /// <summary>La liste est affichée : on ne la touche que depuis le fil de l'interface (les écrans chargent aussi en arrière-plan).
    /// Sans application Avalonia (tests de ViewModels), on ne touche pas au Dispatcher : y accéder le lierait au mauvais fil.</summary>
    private void SurFilInterface(Action action)
    {
        if (Avalonia.Application.Current is null) { lock (Actives) action(); }
        else if (Dispatcher.UIThread.CheckAccess()) action();
        // Application de test partagée (sans cycle de vie de bureau) : aucune boucle d'affichage n'attend ce message.
        else if (Avalonia.Application.Current.ApplicationLifetime is null) { lock (Actives) action(); }
        else Dispatcher.UIThread.Post(action);
    }

    private Notification Ajouter(Notification notification)
    {
        SurFilInterface(() => Empiler(notification));
        return notification;
    }

    private void Empiler(Notification notification)
    {
        // Le même message deux fois de suite ne s'empile pas.
        for (var i = Actives.Count - 1; i >= 0; i--)
            if (Actives[i].Message == notification.Message) Actives.RemoveAt(i);
        Actives.Add(notification);
        while (Actives.Count > Maximum) Actives.RemoveAt(0);
    }
}
