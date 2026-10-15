using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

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
    public partial string? DateDebutErreur { get; set; }

    [ObservableProperty]
    public partial string? DateFinErreur { get; set; }

    /// <summary>Avertissement non bloquant (durée inhabituelle, libellé qui ne correspond pas aux dates).</summary>
    [ObservableProperty]
    public partial string? Avertissement { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierAnneeScolaireViewModel(AnneeScolaireApiDto annee, IAnneeScolaireRepository serviceAnneesScolaires)
    {
        _anneeScolaireId = annee.Id;
        _serviceAnneesScolaires = serviceAnneesScolaires;

        Libelle = annee.Libelle;
        DateDebut = DatesCalendaires.VersSelecteur(annee.DateDebut);
        DateFin = DatesCalendaires.VersSelecteur(annee.DateFin);
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        // Contrôle immédiat de ce qui se voit sur le formulaire seul ; l'unicité du libellé, l'absence de chevauchement avec les autres
        // années et la tenue des périodes dans les nouvelles dates sont vérifiées par le service (RAPPORT.md §96) et affichées ici.
        var resultat = ReglesAnneeScolaire.Valider(Libelle,
            DateDebut is { } d ? DatesCalendaires.DepuisSelecteur(d) : null,
            DateFin is { } f ? DatesCalendaires.DepuisSelecteur(f) : null, []);
        LibelleErreur = resultat.Erreur(ReglesAnneeScolaire.ChampLibelle);
        DateDebutErreur = resultat.Erreur(ReglesAnneeScolaire.ChampDateDebut);
        DateFinErreur = resultat.Erreur(ReglesAnneeScolaire.ChampDateFin);
        Avertissement = resultat.EstValide ? resultat.Avertissement(ReglesAnneeScolaire.ChampDateFin) ?? resultat.Avertissement(ReglesAnneeScolaire.ChampLibelle) : null;
        if (!resultat.EstValide) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceAnneesScolaires.ModifierAnneeScolaireAsync(_anneeScolaireId,
                new ModifierAnneeScolaireApiRequest(TexteNormalise.Nettoyer(Libelle),
                    DatesCalendaires.DepuisSelecteur(DateDebut!.Value), DatesCalendaires.DepuisSelecteur(DateFin!.Value)), CancellationToken.None);
            Fermer(true);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = "L'année scolaire n'a pas pu être modifiée sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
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
