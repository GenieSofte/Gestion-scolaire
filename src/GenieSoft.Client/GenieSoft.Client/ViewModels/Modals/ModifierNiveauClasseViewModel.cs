using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Modifier un niveau scolaire" (refonte Paramètres,
/// 2026-09-21 ; extension du 2026-10-06 pour l'association à un examen
/// national) — le cycle n'est pas modifiable (voir NiveauClasse.Modifier
/// côté Domain), le nom et l'examen associé le sont, via PUT
/// /api/niveaux-classes/{id}. L'association détermine quelles classes de ce
/// niveau seront proposées à la création d'une session BEPC/Bac/CAP/BEP/Bac
/// Pro/BTS (voir CreerSessionExamenHandler).</summary>
public sealed partial class ModifierNiveauClasseViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _niveauClasseId;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    public IReadOnlyList<OptionTypeExamen> OptionsExamen => OptionsTypeExamen.Toutes;

    [ObservableProperty]
    public partial OptionTypeExamen OptionExamenSelectionnee { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierNiveauClasseViewModel(NiveauClasseApiDto niveau, INiveauClasseRepository serviceNiveauxClasses)
    {
        _niveauClasseId = niveau.Id;
        _serviceNiveauxClasses = serviceNiveauxClasses;

        Nom = niveau.Nom;
        OptionExamenSelectionnee = OptionsTypeExamen.Toutes.First(o => o.Valeur == niveau.TypeExamenAssocie);
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire." : null;
        if (NomErreur is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceNiveauxClasses.ModifierNiveauClasseAsync(
                _niveauClasseId, new ModifierNiveauClasseApiRequest(Nom, OptionExamenSelectionnee.Valeur), CancellationToken.None);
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
