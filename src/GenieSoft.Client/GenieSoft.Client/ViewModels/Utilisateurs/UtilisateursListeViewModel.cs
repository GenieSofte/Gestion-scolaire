using System;
using System.Collections.ObjectModel;
using System.Linq;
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
/// <see cref="ServiceUtilisateurs"/>). Recherche, filtre de statut et tri de
/// colonne sont VISUELS SEULEMENT, comme pour les listes précédentes.
/// </summary>
public partial class UtilisateursListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IUtilisateurRepository _serviceUtilisateurs;

    public ObservableCollection<UtilisateurLigne> Lignes { get; } = [];

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool FiltreStatutVisible { get; set; } = true;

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
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} utilisateur(s) sélectionné(s)";

    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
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
                var ligne = new UtilisateurLigne(utilisateur.NomComplet, utilisateur.NomUtilisateur, utilisateur.Actif);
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
            TexteToolbar = $"{utilisateurs.Count} sur {utilisateurs.Count}";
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

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void RetirerFiltreStatut() => FiltreStatutVisible = false;

    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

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
