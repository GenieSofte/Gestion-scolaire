using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Regles;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Modifier un type d'évaluation" (refonte Paramètres,
/// 2026-09-21) — réservée aux types propres à l'établissement (jamais un
/// type système, voir TypeEvaluation.Modifier côté Domain), via
/// PUT /api/types-evaluation/{id}.</summary>
public sealed partial class ModifierTypeEvaluationViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _typeEvaluationId;
    private readonly ITypeEvaluationRepository _serviceTypesEvaluation;

    [ObservableProperty]
    public partial string Code { get; set; }

    [ObservableProperty]
    public partial string? CodeErreur { get; set; }

    [ObservableProperty]
    public partial string Libelle { get; set; }

    [ObservableProperty]
    public partial string? LibelleErreur { get; set; }

    /// <summary>Indice de la catégorie dans <see cref="LibellesBulletin.Categories"/> : c'est elle qui range les notes de ce type
    /// dans la bonne composante du bulletin (notes de classe, composition…).</summary>
    [ObservableProperty]
    public partial int CategorieIndex { get; set; }

    public System.Collections.Generic.IReadOnlyList<string> LibellesCategories => LibellesBulletin.LibellesCategories;

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierTypeEvaluationViewModel(TypeEvaluationApiDto type, ITypeEvaluationRepository serviceTypesEvaluation)
    {
        _typeEvaluationId = type.Id;
        _serviceTypesEvaluation = serviceTypesEvaluation;

        Code = type.Code;
        Libelle = type.Libelle;
        CategorieIndex = LibellesBulletin.IndiceCategorie(type.Categorie);
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        // Le code est immuable (RAPPORT.md §96) : seul le libellé se renomme. L'unicité du libellé est vérifiée par le service.
        CodeErreur = null;
        LibelleErreur = ReglesTypeEvaluation.Valider(null, Libelle, [], verifierCode: false).Erreur(ReglesTypeEvaluation.ChampLibelle);
        if (LibelleErreur is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceTypesEvaluation.ModifierTypeEvaluationAsync(_typeEvaluationId, new ModifierTypeEvaluationApiRequest(Code, TexteNormalise.Nettoyer(Libelle), LibellesBulletin.CategorieA(CategorieIndex)), CancellationToken.None);
            Fermer(true);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = "Le type d'évaluation n'a pas pu être modifié sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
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
