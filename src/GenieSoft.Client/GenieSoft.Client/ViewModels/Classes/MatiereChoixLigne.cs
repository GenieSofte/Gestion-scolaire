using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>Une ligne de la section "Matières enseignées" de ClassesNouveauViewModel (Point 7.2
/// de l'audit) — remplace l'ancienne paire ProfPrincipalSelectionne/MatiereSelectionnee
/// (sélection simple, une seule matière possible à la création) par une sélection multiple :
/// une classe peut avoir plusieurs matières, chacune avec son propre enseignant. Le concept de
/// "professeur principal" devient un drapeau sur une de ces lignes (<see cref="EstTitulaire"/>)
/// plutôt qu'un champ séparé — recommandation explicite de l'audit (§7.2, point 6).</summary>
public sealed partial class MatiereChoixLigne : ObservableObject
{
    public MatiereApiDto Matiere { get; }

    [ObservableProperty]
    public partial bool EstCochee { get; set; }

    [ObservableProperty]
    public partial EnseignantApiDto? EnseignantSelectionne { get; set; }

    /// <summary>Au plus une ligne peut être titulaire à la fois, parmi les lignes cochées
    /// (appliqué par ClassesNouveauViewModel.OnMatiereTitulaireDesignee, pas ici — cette classe
    /// reste un simple conteneur observable, sans connaître les autres lignes de la liste).</summary>
    [ObservableProperty]
    public partial bool EstTitulaire { get; set; }

    public MatiereChoixLigne(MatiereApiDto matiere) => Matiere = matiere;
}
