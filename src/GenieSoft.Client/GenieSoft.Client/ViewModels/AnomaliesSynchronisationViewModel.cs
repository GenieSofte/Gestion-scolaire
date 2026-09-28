using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels;

/// <summary>
/// Alimente AnomaliesSynchronisationView : la visibilité des conflits de
/// synchronisation (JournalConflit, GET/POST api/journaux-conflit) — nouvel
/// écran, coquille jamais construite avant ce lot (voir
/// docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md).
/// V1 "Conflits" seulement : la Quarantaine (ChangementSortant) attend un
/// LocalChangementSortantRepository côté Sidikou, hors périmètre explicite.
/// Écran sidebar direct (groupe "Système"), sans navigation paramétrée
/// entrante — même patron double constructeur/chargement asynchrone au
/// constructeur que TableauDeBordEnseignantViewModel. Le changement de filtre
/// redemande à l'Api (le paramètre ?statut= existe précisément pour ça)
/// plutôt que de filtrer localement une liste déjà chargée.
/// </summary>
public partial class AnomaliesSynchronisationViewModel : ViewModelBase
{
    private readonly IJournalConflitRepository _serviceJournauxConflit;

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Système", false),
        new("Anomalies de synchronisation", true),
    ];

    public ObservableCollection<AnomalieConflitLigne> Lignes { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool EstVide => EstPret && Lignes.Count == 0;

    /// <summary>Message d'échec de la dernière action Résoudre/Ignorer —
    /// distinct d'<see cref="ErreurChargement"/> pour qu'un échec d'action ne
    /// masque jamais la liste déjà affichée.</summary>
    [ObservableProperty]
    public partial string? ErreurAction { get; set; }

    [ObservableProperty]
    public partial FiltreStatutConflit FiltreStatut { get; set; } = FiltreStatutConflit.Tous;

    public AnomaliesSynchronisationViewModel() : this(new ServiceJournauxConflit())
    {
    }

    public AnomaliesSynchronisationViewModel(IJournalConflitRepository serviceJournauxConflit)
    {
        _serviceJournauxConflit = serviceJournauxConflit;

        _ = ChargerConflitsAsync();
    }

    partial void OnFiltreStatutChanged(FiltreStatutConflit value) => _ = ChargerConflitsAsync();

    private async Task ChargerConflitsAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        ErreurAction = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les anomalies de synchronisation.";
            EstChargement = false;
            return;
        }

        try
        {
            var filtreApi = VersFiltreApi(FiltreStatut);
            var conflits = await _serviceJournauxConflit.ObtenirConflitsAsync(filtreApi, CancellationToken.None);
            Lignes.Clear();
            foreach (var conflit in conflits) Lignes.Add(Projeter(conflit));
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = ex is AppelApiEchoueException
                ? ex.Message
                : "Serveur injoignable — les conflits ne peuvent pas être consultés hors connexion.";
            Lignes.Clear();
        }
        finally
        {
            EstChargement = false;
        }
    }

    private static StatutConflitApi? VersFiltreApi(FiltreStatutConflit filtre) => filtre switch
    {
        FiltreStatutConflit.Detecte => StatutConflitApi.Detecte,
        FiltreStatutConflit.EnAnalyse => StatutConflitApi.EnAnalyse,
        FiltreStatutConflit.Resolu => StatutConflitApi.Resolu,
        FiltreStatutConflit.Ignore => StatutConflitApi.Ignore,
        _ => null,
    };

    private static AnomalieConflitLigne Projeter(JournalConflitApiDto dto) => new(
        dto.Id, LibellesTablesConflit.ObtenirLibelle(dto.NomTable), dto.EnregistrementId.ToString(),
        dto.Statut, FormaterDate(dto.DetecteLe), dto.ResoluLe is { } resoluLe ? FormaterDate(resoluLe) : null);

    private static string FormaterDate(DateTime date)
    {
        var local = date.ToLocalTime();
        var aujourdHui = DateTime.Today;
        if (local.Date == aujourdHui) return $"Aujourd'hui, {local:HH:mm}";
        if (local.Date == aujourdHui.AddDays(-1)) return $"Hier, {local:HH:mm}";
        return local.ToString("dd/MM/yyyy HH:mm");
    }

    /// <summary>"Résoudre" d'une ligne encore actionnable (Détecté/En
    /// analyse) — voir AnomalieConflitLigne.ActionsVisibles.</summary>
    [RelayCommand]
    private Task Resoudre(AnomalieConflitLigne ligne) => ChangerStatutAsync(ligne, StatutConflitApi.Resolu);

    /// <summary>"Ignorer" d'une ligne encore actionnable.</summary>
    [RelayCommand]
    private Task Ignorer(AnomalieConflitLigne ligne) => ChangerStatutAsync(ligne, StatutConflitApi.Ignore);

    private async Task ChangerStatutAsync(AnomalieConflitLigne ligne, StatutConflitApi nouveauStatut)
    {
        try
        {
            await _serviceJournauxConflit.ChangerStatutAsync(ligne.Id, nouveauStatut, CancellationToken.None);
            ligne.Statut = nouveauStatut;
            ligne.ResoluLeAffiche = FormaterDate(DateTime.UtcNow);
            ErreurAction = null;
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurAction = ex is AppelApiEchoueException
                ? ex.Message
                : "Serveur injoignable — l'action n'a pas pu être enregistrée.";
        }
    }
}
