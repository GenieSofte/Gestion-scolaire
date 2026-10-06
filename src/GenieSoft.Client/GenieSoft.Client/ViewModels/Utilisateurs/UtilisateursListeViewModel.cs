using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Utilisateurs;

/// <summary>
/// Alimente UtilisateursListeView avec les utilisateurs réels de
/// l'établissement du poste (GET /api/utilisateurs via
/// <see cref="ServiceUtilisateurs"/>).
///
/// Réécriture du 2026-10-06 (audit équipe pluridisciplinaire, RAPPORT.md
/// §62) : recherche (nom/identifiant), filtre de statut et tri de colonne
/// sont désormais réellement appliqués sur <see cref="LignesAffichees"/>
/// (auparavant purement visuels) — même convention que les listes
/// précédentes (Matières, Examens…). "Exporter" (barre de sélection) est
/// désormais câblé, même patron CSV que MatieresListeViewModel.
/// </summary>
public partial class UtilisateursListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IUtilisateurRepository _serviceUtilisateurs;

    /// <summary>Tous les utilisateurs chargés — la sélection
    /// (<see cref="UtilisateurLigne.EstSelectionne"/>) porte sur ces
    /// instances, partagées avec <see cref="LignesAffichees"/>.</summary>
    public ObservableCollection<UtilisateurLigne> Lignes { get; } = [];

    /// <summary>Sous-ensemble filtré (recherche + statut) et trié de
    /// <see cref="Lignes"/> — c'est cette collection que l'ItemsSource de la
    /// ListBox lie.</summary>
    public ObservableCollection<UtilisateurLigne> LignesAffichees { get; } = [];

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    partial void OnTermeRechercheChanged(string value) => AppliquerFiltreEtTri();

    /// <summary>Chip "Statut : Actif" — réellement appliqué désormais :
    /// visible (par défaut), seuls les comptes actifs sont affichés ; retiré
    /// (<see cref="RetirerFiltreStatut"/>), tous les comptes le sont.</summary>
    [ObservableProperty]
    public partial bool FiltreStatutVisible { get; set; } = true;

    [ObservableProperty]
    public partial bool TriAscendant { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    [ObservableProperty]
    public partial string TexteEnTete { get; set; } = "Chargement…";

    [ObservableProperty]
    public partial string TexteToolbar { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MessageErreurExport { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmationExport { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} utilisateur(s) sélectionné(s)";

    public bool ToutSelectionne
    {
        get => LignesAffichees.Count > 0 && LignesAffichees.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in LignesAffichees) ligne.EstSelectionne = value;
        }
    }

    public UtilisateursListeViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IUtilisateurRepository>())
    {
    }

    public UtilisateursListeViewModel(IUtilisateurRepository serviceUtilisateurs)
    {
        _serviceUtilisateurs = serviceUtilisateurs;
        _ = ChargerUtilisateursAsync();
    }

    private async Task ChargerUtilisateursAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des utilisateurs.";
            EstChargement = false;
            return;
        }

        try
        {
            var utilisateurs = await _serviceUtilisateurs.ObtenirUtilisateursAsync(CancellationToken.None);

            Lignes.Clear();
            foreach (var utilisateur in utilisateurs)
            {
                var ligne = new UtilisateurLigne(
                    utilisateur.Id, utilisateur.NomComplet, utilisateur.NomUtilisateur, utilisateur.Actif,
                    utilisateur.Telephone, utilisateur.Email, utilisateur.DerniereConnexion, utilisateur.TentativesEchec, utilisateur.VerrouilleJusquA);
                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(UtilisateurLigne.EstSelectionne)) RecalculerSelection();
                };
                Lignes.Add(ligne);
            }

            TexteEnTete = utilisateurs.Count switch
            {
                0 => "Aucun utilisateur",
                1 => "1 utilisateur",
                _ => $"{utilisateurs.Count} utilisateurs",
            };
            AppliquerFiltreEtTri();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (DomainException ex)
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

    private void AppliquerFiltreEtTri()
    {
        IEnumerable<UtilisateurLigne> filtrees = Lignes;
        if (FiltreStatutVisible) filtrees = filtrees.Where(l => l.Actif);

        var terme = TermeRecherche.Trim();
        if (terme.Length > 0)
            filtrees = filtrees.Where(l => l.Nom.Contains(terme, StringComparison.OrdinalIgnoreCase) || l.Identifiant.Contains(terme, StringComparison.OrdinalIgnoreCase));

        filtrees = TriAscendant
            ? filtrees.OrderBy(l => l.Nom, StringComparer.OrdinalIgnoreCase)
            : filtrees.OrderByDescending(l => l.Nom, StringComparer.OrdinalIgnoreCase);

        LignesAffichees.Clear();
        foreach (var ligne in filtrees) LignesAffichees.Add(ligne);
        TexteToolbar = $"{LignesAffichees.Count} sur {Lignes.Count}";
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void RetirerFiltreStatut()
    {
        FiltreStatutVisible = false;
        AppliquerFiltreEtTri();
    }

    /// <summary>Tête de colonne "Utilisateur" : tri réellement câblé, même
    /// convention que MatieresListeViewModel.BasculerTri.</summary>
    [RelayCommand]
    private void BasculerTri()
    {
        TriAscendant = !TriAscendant;
        AppliquerFiltreEtTri();
    }

    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <summary>"Exporter" (barre de sélection) : même patron CSV que
    /// MatieresListeViewModel.ConstruireExportCsv — jusqu'ici inerte.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var selection = Lignes.Where(l => l.EstSelectionne).ToList();
        var builder = new StringBuilder();
        builder.AppendLine("Nom complet;Identifiant;Statut;Téléphone;Email");
        foreach (var ligne in selection)
        {
            builder.AppendLine(string.Join(';',
                ChamperCsv(ligne.Nom),
                ChamperCsv(ligne.Identifiant),
                ChamperCsv(ligne.StatutLibelle),
                ChamperCsv(ligne.Telephone ?? string.Empty),
                ChamperCsv(ligne.Email ?? string.Empty)));
        }

        var nomFichier = $"utilisateurs-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    private static string ChamperCsv(string valeur) =>
        valeur.Contains(';') || valeur.Contains('"') || valeur.Contains('\n')
            ? $"\"{valeur.Replace("\"", "\"\"")}\""
            : valeur;

    public void DemarrerExport()
    {
        MessageErreurExport = null;
        MessageConfirmationExport = null;
    }

    public void SignalerExportReussi(string nomFichier) => MessageConfirmationExport = $"Export enregistré : {nomFichier}.";

    public void SignalerExportEchoue(string raison) => MessageErreurExport = $"Impossible d'enregistrer le fichier : {raison}";

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelUtilisateur() => NavigationDemandee?.Invoke(this, "utilisateurs-nouveau");

    /// <summary>"Voir la fiche" (menu "…" de chaque ligne) : navigation réelle
    /// vers la fiche complète de l'utilisateur — même patron que
    /// MatieresListeViewModel/EnseignantsListeViewModel.VoirFiche.</summary>
    [RelayCommand]
    private void VoirFiche(UtilisateurLigne ligne)
    {
        ContexteFicheUtilisateur.Prochain = ligne;
        NavigationDemandee?.Invoke(this, "utilisateurs-fiche");
    }
}
