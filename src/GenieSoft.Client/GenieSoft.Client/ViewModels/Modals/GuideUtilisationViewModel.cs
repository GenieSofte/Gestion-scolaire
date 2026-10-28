using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Un chapitre du guide : son titre (le « ## » du texte) et ses blocs, sans ce titre.</summary>
public sealed record ChapitreGuide(string Titre, IReadOnlyList<BlocJuridique> Blocs);

/// <summary>Guide d'utilisation (2026-10-28), depuis le bouton Aide de la barre latérale ou l'écran de connexion : sommaire des chapitres
/// à gauche, chapitre choisi à droite. Ce qui précède le premier chapitre forme la « Présentation ».</summary>
public sealed partial class GuideUtilisationViewModel : ModalViewModelBase<bool>
{
    public string Titre => "Guide d'utilisation";

    public IReadOnlyList<ChapitreGuide> Chapitres { get; }

    [ObservableProperty]
    public partial ChapitreGuide? ChapitreSelectionne { get; set; }

    public GuideUtilisationViewModel()
    {
        Chapitres = Decouper(TexteJuridique.Analyser(GuideUtilisationClient.Texte));
        ChapitreSelectionne = Chapitres[0];
    }

    private static IReadOnlyList<ChapitreGuide> Decouper(IReadOnlyList<BlocJuridique> blocs)
    {
        var chapitres = new List<ChapitreGuide>();
        var titre = "Présentation";
        var contenu = new List<BlocJuridique>();
        foreach (var bloc in blocs.Where(b => b.Type != TypeBlocJuridique.Titre))
        {
            if (bloc.Type == TypeBlocJuridique.Section)
            {
                chapitres.Add(new ChapitreGuide(titre, contenu));
                titre = bloc.TexteBrut;
                contenu = [];
            }
            else
            {
                contenu.Add(bloc);
            }
        }

        chapitres.Add(new ChapitreGuide(titre, contenu));
        return chapitres;
    }

    [RelayCommand]
    private void Fermer() => Fermer(true);
}
