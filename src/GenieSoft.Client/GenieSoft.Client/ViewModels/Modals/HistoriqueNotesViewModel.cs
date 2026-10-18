using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Une ligne lisible de l'historique d'une note : quand, par qui, ce qui s'est passé, de quoi à quoi.</summary>
public sealed record LigneHistorique(string Quand, string Auteur, string Action, string? Eleve, string Changement, string? Motif)
{
    public bool AUnEleve => Eleve is not null;
    public bool AUnMotif => !string.IsNullOrWhiteSpace(Motif);

    /// <summary>Traduit une entrée du journal des notes en ligne lisible (RAPPORT.md §110, lot 1F). Les codes d'action (« creation », « retrait »…) ne sont JAMAIS montrés tels quels.</summary>
    public static LigneHistorique Depuis(EntreeHistoriqueNote entree, string? nomEleve)
    {
        var quand = DateTime.SpecifyKind(entree.QuandUtc, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        var (action, changement) = entree.Action switch
        {
            ActionsJournalNotes.Creation => ("Première saisie", $"Non noté → {Valeur(entree.NouvelleValeur)}"),
            ActionsJournalNotes.Absence => ("Marqué absent", $"{(entree.AncienneValeur is null ? "Non noté" : Valeur(entree.AncienneValeur))} → Absent"),
            ActionsJournalNotes.Retrait => ("Remis à « non noté »", $"{(entree.AncienneValeur is null ? "Absent" : Valeur(entree.AncienneValeur))} → Non noté"),
            ActionsJournalNotes.Modification => ("Modification", $"{(entree.AncienneValeur is null ? "Absent" : Valeur(entree.AncienneValeur))} → {Valeur(entree.NouvelleValeur)}"),
            _ => ("Modification", $"{Valeur(entree.AncienneValeur)} → {Valeur(entree.NouvelleValeur)}"),
        };

        return new LigneHistorique(quand, entree.NomAuteur, action, nomEleve, changement, entree.Motif);
    }

    private static string Valeur(decimal? valeur) => valeur is { } v ? ReglesNote.FormaterNombre(v) : "Non noté";
}

/// <summary>Modale « Historique » d'une évaluation ou d'une note (RAPPORT.md §110, lot 1F) : la liste, de la plus récente à la plus ancienne, de ce qui a changé dans les notes — qui, quand, ancienne → nouvelle valeur.
/// Lecture seule. Avant, ce journal existait en base (côté serveur seulement) mais aucun écran ne le montrait.</summary>
public sealed partial class HistoriqueNotesViewModel : ModalViewModelBase<bool>
{
    public HistoriqueNotesViewModel(string titre, string sousTitre, IReadOnlyList<LigneHistorique> lignes, bool tronque)
    {
        Titre = titre;
        SousTitre = sousTitre;
        Lignes = lignes;
        Tronque = tronque;
    }

    public string Titre { get; }
    public string SousTitre { get; }
    public IReadOnlyList<LigneHistorique> Lignes { get; }

    /// <summary>Vrai si l'historique est plus long que la liste affichée.</summary>
    public bool Tronque { get; }

    public bool EstVide => Lignes.Count == 0;
    public bool ALignes => Lignes.Count > 0;

    public string MessageVide => "Aucune modification n'a encore été enregistrée pour ces notes.";

    public string MessageTronque => $"Seules les {Lignes.Count} modifications les plus récentes sont affichées.";

    [RelayCommand]
    private void Terminer() => Fermer(true);
}
