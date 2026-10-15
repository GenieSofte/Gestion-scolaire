using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Modifier une période de notation" (refonte Paramètres,
/// 2026-09-21) — édite Nom, date de début et date de fin via
/// PUT /api/periodes-notation/{id}.</summary>
public sealed partial class ModifierPeriodeNotationViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _periodeNotationId;
    private readonly IPeriodeNotationRepository _servicePeriodesNotation;

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateDebut { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateFin { get; set; }

    [ObservableProperty]
    public partial string? DateDebutErreur { get; set; }

    [ObservableProperty]
    public partial string? DateFinErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierPeriodeNotationViewModel(PeriodeNotationApiDto periode, IPeriodeNotationRepository servicePeriodesNotation)
    {
        _periodeNotationId = periode.Id;
        _servicePeriodesNotation = servicePeriodesNotation;

        Nom = periode.Nom;
        DateDebut = DatesCalendaires.VersSelecteur(periode.DateDebut);
        DateFin = DatesCalendaires.VersSelecteur(periode.DateFin);
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        // Contrôle immédiat de ce qui se voit sur le formulaire seul ; le service vérifie ensuite que la période reste dans les dates de
        // son année, sans chevaucher les autres, et sous un nom unique (RAPPORT.md §96).
        var resultat = ReglesPeriodeNotation.Valider(Nom,
            DateDebut is { } d ? DatesCalendaires.DepuisSelecteur(d) : null,
            DateFin is { } f ? DatesCalendaires.DepuisSelecteur(f) : null, null, []);
        NomErreur = resultat.Erreur(ReglesPeriodeNotation.ChampNom);
        DateDebutErreur = resultat.Erreur(ReglesPeriodeNotation.ChampDateDebut);
        DateFinErreur = resultat.Erreur(ReglesPeriodeNotation.ChampDateFin);
        if (!resultat.EstValide) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _servicePeriodesNotation.ModifierPeriodeNotationAsync(_periodeNotationId,
                new ModifierPeriodeNotationApiRequest(TexteNormalise.Nettoyer(Nom),
                    DatesCalendaires.DepuisSelecteur(DateDebut!.Value), DatesCalendaires.DepuisSelecteur(DateFin!.Value)), CancellationToken.None);
            Fermer(true);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = "La période de notation n'a pas pu être modifiée sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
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
