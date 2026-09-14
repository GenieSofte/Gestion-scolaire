using System;

namespace GenieSoft.Client.ViewModels;

/// <summary>
/// Un ViewModel de contenu (pas une AppShell) qui peut demander une
/// navigation vers un autre écran du catalogue — ex. le bouton "Nouvel
/// élève" d'une liste. Même contrat que
/// <see cref="GenieSoft.Client.Controls.AppShell.NavigationDemandee"/>
/// (même signature d'évènement, mêmes clés de <see
/// cref="MainViewModel"/>._ecranParCleNav) pour que MainViewModel traite les
/// deux sources identiquement, via le même gestionnaire.
/// </summary>
public interface IDemandeNavigation
{
    event EventHandler<string>? NavigationDemandee;
}
