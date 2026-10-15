using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Un niveau dont on peut copier les tarifs, avec le nombre de tarifs qu'il porte pour la période affichée.</summary>
public sealed record SourceNiveau(Guid Id, string Nom, int NombreTarifs)
{
    public string Libelle => $"{Nom} ({NombreTarifs} tarif{(NombreTarifs > 1 ? "s" : string.Empty)})";
}

/// <summary>Modale « Copier depuis un autre niveau » (RAPPORT.md §100, Phase 1) : recopie, vers le niveau choisi, les tarifs d'un autre niveau pour la période
/// affichée — seulement ceux que le niveau cible n'a pas déjà (rien n'est écrasé). Pratique quand deux niveaux voisins partagent leurs montants.
/// Résultat : l'identifiant du niveau source, ou <see langword="null"/> si l'utilisateur annule.</summary>
public sealed partial class CopierTarifsNiveauViewModel : ModalViewModelBase<Guid?>
{
    public CopierTarifsNiveauViewModel(string cibleNom, string periodeNom, IReadOnlyList<SourceNiveau> sources)
    {
        CibleNom = cibleNom;
        PeriodeNom = periodeNom;
        Sources = sources;
    }

    public string CibleNom { get; }

    public string PeriodeNom { get; }

    public IReadOnlyList<SourceNiveau> Sources { get; }

    public string Resume => $"Les tarifs du niveau choisi seront copiés vers {CibleNom} pour « {PeriodeNom} ». Les tarifs que {CibleNom} a déjà ne seront pas modifiés.";

    [ObservableProperty]
    public partial SourceNiveau? SourceSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? SourceErreur { get; set; }

    partial void OnSourceSelectionneeChanged(SourceNiveau? value) => SourceErreur = null;

    [RelayCommand]
    private void Copier()
    {
        if (SourceSelectionnee is null)
        {
            SourceErreur = "Choisissez le niveau dont vous voulez copier les tarifs.";
            return;
        }

        Fermer(SourceSelectionnee.Id);
    }

    [RelayCommand]
    private void Annuler() => Fermer(null);
}
