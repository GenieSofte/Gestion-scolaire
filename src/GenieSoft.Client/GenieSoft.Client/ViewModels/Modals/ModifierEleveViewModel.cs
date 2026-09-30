using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Modifier un élève" (2026-09-21, refonte Élèves validée — demandée
/// explicitement comme modale plutôt que réutilisation de l'écran "Nouvel
/// élève" en plein écran, contrairement au prototype eleves-nouveau.html?
/// edit=1). Édite les champs réellement mutables d'un élève (Prénom, Nom,
/// Date de naissance, Sexe, via PUT /api/eleves/{id}) — même gabarit que
/// ModifierEnseignantViewModel. Matricule et statut ne sont PAS éditables
/// ici : le matricule est immuable après création, et le statut a sa propre
/// action dédiée (Archiver/Réactiver, voir ElevesListeViewModel).
/// </summary>
public sealed partial class ModifierEleveViewModel : ModalViewModelBase<bool>
{
    private readonly EleveLigne _eleve;
    private readonly IEleveRepository _serviceEleves;

    [ObservableProperty]
    public partial string Prenom { get; set; }

    [ObservableProperty]
    public partial string? PrenomErreur { get; set; }

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateNaissance { get; set; }

    [ObservableProperty]
    public partial string? DateNaissanceErreur { get; set; }

    [ObservableProperty]
    public partial string Sexe { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierEleveViewModel(EleveLigne eleve, IEleveRepository serviceEleves)
    {
        _eleve = eleve;
        _serviceEleves = serviceEleves;

        Prenom = eleve.Prenom;
        Nom = eleve.NomFamille;
        DateNaissance = eleve.DateNaissance == default ? null : new DateTimeOffset(eleve.DateNaissance);
        Sexe = eleve.Sexe ?? string.Empty;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        PrenomErreur = string.IsNullOrWhiteSpace(Prenom) ? "Le prénom est obligatoire." : null;
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire." : null;
        DateNaissanceErreur = DateNaissance is null ? "La date de naissance est obligatoire." : null;

        if (PrenomErreur is not null || NomErreur is not null || DateNaissanceErreur is not null)
        {
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceEleves.ModifierEleveAsync(
                _eleve.Id,
                new ModifierEleveApiRequest(Prenom, Nom, DateNaissance!.Value.Date, string.IsNullOrWhiteSpace(Sexe) ? null : Sexe),
                CancellationToken.None);

            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
