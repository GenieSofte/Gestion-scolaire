using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Modifier une année scolaire" (refonte Paramètres,
/// 2026-09-21), même gabarit que ModifierMatiereViewModel — édite Libellé,
/// date de début et date de fin via PUT /api/annees-scolaires/{id}.</summary>
public sealed partial class ModifierAnneeScolaireViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _anneeScolaireId;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;

    [ObservableProperty]
    public partial string Libelle { get; set; }

    [ObservableProperty]
    public partial string? LibelleErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateDebut { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateFin { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierAnneeScolaireViewModel(AnneeScolaireApiDto annee, IAnneeScolaireRepository serviceAnneesScolaires)
    {
        _anneeScolaireId = annee.Id;
        _serviceAnneesScolaires = serviceAnneesScolaires;

        Libelle = annee.Libelle;
        DateDebut = annee.DateDebut;
        DateFin = annee.DateFin;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        LibelleErreur = string.IsNullOrWhiteSpace(Libelle) ? "Le libellé est obligatoire."
            : DateFin <= DateDebut ? "La date de fin doit être postérieure à la date de début."
            : null;
        if (LibelleErreur is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceAnneesScolaires.ModifierAnneeScolaireAsync(_anneeScolaireId,
                new ModifierAnneeScolaireApiRequest(Libelle, DateDebut!.Value.UtcDateTime, DateFin!.Value.UtcDateTime), CancellationToken.None);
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
