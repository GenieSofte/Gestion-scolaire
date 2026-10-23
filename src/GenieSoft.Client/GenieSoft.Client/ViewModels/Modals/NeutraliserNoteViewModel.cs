using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Neutraliser la note » (RAPPORT.md §120) : le motif est obligatoire (un motif de la liste, plus une précision pour « Autre »). La
/// note reste visible, barrée, et ne compte plus. Ferme avec le motif à enregistrer (<see cref="ReglesNote.ComposerMotif"/>), ou null si
/// l'utilisateur annule.</summary>
public sealed partial class NeutraliserNoteViewModel : ModalViewModelBase<string?>
{
    public NeutraliserNoteViewModel(string eleve, string noteTexte)
    {
        Description = $"La note de {eleve} ({noteTexte}) restera visible, barrée, mais ne comptera plus dans aucune moyenne. Vous pourrez la rétablir.";
    }

    public string Description { get; }

    public IReadOnlyList<string> Motifs => MotifsNeutralisation.Tous;

    /// <summary>Indice du motif choisi dans <see cref="Motifs"/> ; -1 tant que rien n'est choisi.</summary>
    [ObservableProperty]
    public partial int MotifIndex { get; set; } = -1;

    [ObservableProperty]
    public partial string Precision { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MotifErreur { get; set; }

    [ObservableProperty]
    public partial string? PrecisionErreur { get; set; }

    private string? MotifChoisi => MotifIndex >= 0 && MotifIndex < Motifs.Count ? Motifs[MotifIndex] : null;

    /// <summary>« Autre » rend la précision obligatoire ; pour les autres motifs elle reste facultative.</summary>
    public bool PrecisionObligatoire => MotifChoisi == MotifsNeutralisation.Autre;

    public string AidePrecision => PrecisionObligatoire
        ? "Obligatoire pour « Autre » : dites en une phrase pourquoi la note est neutralisée."
        : "Facultative : un mot de plus pour la personne qui relira le journal.";

    partial void OnMotifIndexChanged(int value)
    {
        MotifErreur = null;
        PrecisionErreur = null;
        OnPropertyChanged(nameof(PrecisionObligatoire));
        OnPropertyChanged(nameof(AidePrecision));
    }

    partial void OnPrecisionChanged(string value) => PrecisionErreur = null;

    [RelayCommand]
    private void Confirmer()
    {
        var resultat = ReglesNote.ValiderMotifNeutralisation(MotifChoisi, Precision);
        MotifErreur = resultat.Erreur(ReglesNote.ChampMotif);
        PrecisionErreur = resultat.Erreur(ReglesNote.ChampPrecision);
        if (resultat.EstValide)
        {
            Fermer(ReglesNote.ComposerMotif(MotifChoisi, Precision));
        }
    }

    [RelayCommand]
    private void Annuler() => Fermer(null);
}
