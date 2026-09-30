using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.JournalAudit;

/// <summary>
/// Alimente JournalAuditView. Rebranché le 2026-09-21 (recommandation UX/UI
/// validée) sur GET /api/journal-audit — jusque-là 9 entrées codées en dur,
/// aucun service injecté, malgré l'entité et le repository déjà présents
/// côté serveur (seul le contrôleur/la query manquaient). Écran toujours
/// STRICTEMENT en lecture seule (UC-016 : ni exporter, ni modifier, même
/// pour les administrateurs). Recherche et filtres restent visuels
/// seulement, hors périmètre de ce rebranchement.
/// </summary>
public partial class JournalAuditViewModel : ViewModelBase
{
    private readonly IJournalAuditRepository _serviceJournalAudit;

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Paramètres", false),
        new("Journal d'audit", true),
    ];

    public ObservableCollection<EntreeJournalLigne> Entrees { get; } = [];

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial string? ErreurChargement { get; set; }

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool FiltreUtilisateurVisible { get; set; } = true;

    [ObservableProperty]
    public partial bool FiltreTypeActionVisible { get; set; } = true;

    [ObservableProperty]
    public partial bool FiltreDateVisible { get; set; } = true;

    [RelayCommand]
    private void RetirerFiltreUtilisateur() => FiltreUtilisateurVisible = false;

    [RelayCommand]
    private void RetirerFiltreTypeAction() => FiltreTypeActionVisible = false;

    [RelayCommand]
    private void RetirerFiltreDate() => FiltreDateVisible = false;

    public JournalAuditViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IJournalAuditRepository>())
    {
    }

    public JournalAuditViewModel(IJournalAuditRepository serviceJournalAudit)
    {
        _serviceJournalAudit = serviceJournalAudit;

        _ = ChargerJournalAuditAsync();
    }

    private async Task ChargerJournalAuditAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter le journal d'audit.";
            EstChargement = false;
            return;
        }

        try
        {
            var entrees = await _serviceJournalAudit.ObtenirJournalAuditAsync(CancellationToken.None);
            Entrees.Clear();
            foreach (var entree in entrees) Entrees.Add(Projeter(entree));
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }

    private static EntreeJournalLigne Projeter(JournalAuditEntreeApiDto entree) => new(
        FormaterHorodatage(entree.Horodatage), entree.NomUtilisateur, CalculerInitiales(entree.NomUtilisateur),
        VarianteBadgeAudit.Neutral, entree.Action, entree.Module ?? "—", entree.TypeEntite ?? "—");

    private static string FormaterHorodatage(DateTime horodatage)
    {
        var local = horodatage.ToLocalTime();
        var aujourdHui = DateTime.Today;
        if (local.Date == aujourdHui) return $"Aujourd'hui, {local:HH:mm}";
        if (local.Date == aujourdHui.AddDays(-1)) return $"Hier, {local:HH:mm}";
        return local.ToString("dd/MM/yyyy HH:mm");
    }

    private static string CalculerInitiales(string nomComplet)
    {
        var segments = nomComplet.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length switch
        {
            0 => "?",
            1 => segments[0][..1].ToUpperInvariant(),
            _ => (segments[0][..1] + segments[^1][..1]).ToUpperInvariant(),
        };
    }
}
