using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Renommer une filière" (refonte Paramètres, 2026-09-21) —
/// le type de filière n'est pas modifiable (voir Filiere.Modifier côté
/// Domain), seul le nom l'est, via PUT /api/filieres/{id}.</summary>
public sealed partial class ModifierFiliereViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _filiereId;
    private readonly IFiliereRepository _serviceFilieres;
    private readonly Guid _typeFiliereId;

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierFiliereViewModel(FiliereApiDto filiere, IFiliereRepository serviceFilieres)
    {
        _filiereId = filiere.Id;
        _serviceFilieres = serviceFilieres;
        _typeFiliereId = filiere.TypeFiliereId;

        Nom = filiere.Nom;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        // Contrôle du seul formulaire ; le service vérifie l'unicité du nom dans le type de filière (RAPPORT.md §96).
        NomErreur = ReglesFiliere.ValiderFiliere(Nom, _typeFiliereId, []).Erreur(ReglesFiliere.ChampNom);
        if (NomErreur is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceFilieres.ModifierFiliereAsync(_filiereId, new ModifierFiliereApiRequest(TexteNormalise.Nettoyer(Nom)), CancellationToken.None);
            Fermer(true);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = "La filière n'a pas pu être modifiée sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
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
