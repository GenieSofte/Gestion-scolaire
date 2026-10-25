using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Lecture seule d'un document légal (conditions d'utilisation, politique de confidentialité), depuis l'écran de connexion,
/// l'écran d'acceptation ou « Compte et sécurité ». Le titre du document sert de titre à la fenêtre : il n'est pas répété dans le
/// corps.</summary>
public sealed partial class DocumentLegalViewModel : ModalViewModelBase<bool>
{
    public string Titre { get; }
    public string? SousTitre { get; }
    public IReadOnlyList<BlocJuridique> Blocs { get; }

    private DocumentLegalViewModel(string titre, string? sousTitre, string texte)
    {
        Titre = titre;
        SousTitre = sousTitre;
        Blocs = TexteJuridique.Analyser(texte).Where(b => b.Type != TypeBlocJuridique.Titre).ToList();
    }

    public static DocumentLegalViewModel ConditionsUtilisation() =>
        new("Conditions d'utilisation", $"Version du {DocumentsLegauxClient.DateConditionsUtilisation}", DocumentsLegauxClient.ConditionsUtilisation);

    public static DocumentLegalViewModel PolitiqueConfidentialite() =>
        new("Politique de confidentialité", null, DocumentsLegauxClient.PolitiqueConfidentialite);

    [RelayCommand]
    private void Fermer() => Fermer(true);
}
