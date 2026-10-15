using System;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Une période proposée comme « pastille » au-dessus de la matrice des tarifs (RAPPORT.md §100, Phase 1) : la période choisie fixe le jeu de
/// montants affiché. Choisir une période est un état d'AFFICHAGE, jamais une donnée créée — contrairement à l'ancien formulaire, qui présélectionnait la
/// première période et pouvait créer un tarif pour une période que l'utilisateur n'avait pas choisie.</summary>
public sealed partial class ChoixPeriode : ObservableObject
{
    public ChoixPeriode(PeriodeFraisApiDto periode, bool estSelectionnee, Action<ChoixPeriode> selectionner)
    {
        Periode = periode;
        EstSelectionnee = estSelectionnee;
        SelectionnerCommand = new RelayCommand(() => selectionner(this));
    }

    public PeriodeFraisApiDto Periode { get; }

    public string Libelle => Periode.Libelle;

    [ObservableProperty]
    public partial bool EstSelectionnee { get; set; }

    public ICommand SelectionnerCommand { get; }
}
