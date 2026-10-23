using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Domain.Bulletins;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale qui demande le nom d'un modèle de bulletin (RAPPORT.md §119), par exemple celui d'une copie. Le nom suit la règle du
/// Domaine (<see cref="ReglesModeleBulletin"/>) : obligatoire, 80 caractères au plus, unique parmi les modèles de l'école. Ferme avec
/// le nom saisi, ou null si l'utilisateur annule.</summary>
public sealed partial class NomModeleBulletinViewModel : ModalViewModelBase<string?>
{
    private readonly IReadOnlyList<string> _autresNoms;

    public NomModeleBulletinViewModel(string titre, string nomInitial, string texteConfirmer, IReadOnlyList<string> autresNoms)
    {
        Titre = titre;
        TexteConfirmer = texteConfirmer;
        _autresNoms = autresNoms;
        Nom = nomInitial;
    }

    public string Titre { get; }

    public string TexteConfirmer { get; }

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    partial void OnNomChanged(string value) => Valider();

    private bool Valider()
    {
        // Seul le nom compte ici : la définition du modèle est valide d'office (on ne la change pas dans cette modale).
        NomErreur = ReglesModeleBulletin.Valider(Nom, ModelesBulletinPrets.CollegeLycee, _autresNoms).Erreur(ReglesModeleBulletin.ChampNom);
        return NomErreur is null;
    }

    [RelayCommand]
    private void Confirmer()
    {
        if (Valider())
        {
            Fermer(Nom.Trim());
        }
    }

    [RelayCommand]
    private void Annuler() => Fermer(null);
}
