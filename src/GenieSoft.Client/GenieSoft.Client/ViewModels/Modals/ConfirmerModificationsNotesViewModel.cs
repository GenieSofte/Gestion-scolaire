using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Une note déjà enregistrée qui va changer : l'élève, ce qui était enregistré, ce qui va l'être.</summary>
public sealed record ChangementNote(string Eleve, string Avant, string Apres);

/// <summary>Modale « Modifier des notes déjà enregistrées ? » (RAPPORT.md §110, lot 1B) : n'apparaît QUE si l'enregistrement change des notes qui existaient déjà — une première saisie n'a pas de modale, elle a un message
/// de résultat précis. Une confirmation à chaque enregistrement apprendrait à cliquer sans lire ; celle-ci montre « Avant → Après » pour qu'on puisse relire avant de valider. L'ancienne valeur reste dans l'historique.</summary>
public sealed partial class ConfirmerModificationsNotesViewModel : ModalViewModelBase<bool>
{
    /// <summary>Au-delà, la liste est résumée (« et 4 autres modifications ») : la modale reste lisible pour toute une classe.</summary>
    public const int LignesAffichees = 10;

    public ConfirmerModificationsNotesViewModel(string nomEvaluation, IReadOnlyList<ChangementNote> changements)
    {
        NomEvaluation = nomEvaluation;
        Changements = changements.Take(LignesAffichees).ToList();
        var autres = changements.Count - Changements.Count;
        Autres = autres > 0 ? (autres == 1 ? "et 1 autre modification" : $"et {autres} autres modifications") : null;
        Consigne = changements.Count == 1
            ? $"1 note déjà enregistrée pour « {nomEvaluation} » va être modifiée. L'ancienne valeur reste consultable dans l'historique."
            : $"{changements.Count} notes déjà enregistrées pour « {nomEvaluation} » vont être modifiées. Les anciennes valeurs restent consultables dans l'historique.";
    }

    public string NomEvaluation { get; }

    public string Titre => "Modifier des notes déjà enregistrées ?";

    public string Consigne { get; }

    public IReadOnlyList<ChangementNote> Changements { get; }

    /// <summary>« et 4 autres modifications », ou null quand tout est listé.</summary>
    public string? Autres { get; }

    public bool ADesAutres => Autres is not null;

    [RelayCommand]
    private void Confirmer() => Fermer(true);

    [RelayCommand]
    private void Annuler() => Fermer(false);
}
