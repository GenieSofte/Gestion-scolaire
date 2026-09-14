using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Une ligne de la liste des trimestres (parametres.html:167-186,
/// .trimestre-row). ObservableObject (PAS un record, contrairement à
/// NoteLigne/VersementLigne) : ses 3 champs sont mutables et pilotent le
/// recalcul de <see cref="ParametresViewModel.ChevauchementTrimestres"/> à
/// chaque frappe — un record figerait Nom/Debut/Fin à la construction, ce
/// qui interdirait justement la ré-saisie que ce champ existe pour permettre
/// (brief H2). <see cref="Debut"/>/<see cref="Fin"/> sont des
/// <see cref="DateTimeOffset"/>? (pas DateTime?) : c'est le type exact de
/// DatePicker.SelectedDate en Avalonia 12.1.2 (vérifié sur ElevesNouveauView.
/// DateNaissance, même patron C4), donc aucune conversion n'est nécessaire
/// entre la propriété et son binding.
/// </summary>
public partial class TrimestreLigne : ObservableObject
{
    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? Debut { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? Fin { get; set; }

    public TrimestreLigne(string nom, DateTimeOffset? debut, DateTimeOffset? fin)
    {
        Nom = nom;
        Debut = debut;
        Fin = fin;
    }
}
