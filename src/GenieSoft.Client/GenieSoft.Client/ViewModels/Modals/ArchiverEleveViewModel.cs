using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Archiver un élève » (RAPPORT.md §106). Avant, un simple « Archiver cet élève ? / Annuler / Archiver » : aucun motif (transfert, abandon, exclusion…), aucune conséquence annoncée.
/// Le MOTIF est un statut du référentiel de l'établissement qui ne compte pas comme actif (Transféré, Abandon…) : aucune donnée nouvelle, l'historique du statut le garde déjà.
/// Les constats annoncés (classe, solde restant dû) viennent de la base, jamais supposés : l'archivage n'annule aucune dette.</summary>
public sealed partial class ArchiverEleveViewModel : ModalViewModelBase<bool>
{
    private readonly EleveLigne _eleve;
    private readonly IEleveRepository _eleves;

    public ArchiverEleveViewModel(EleveLigne eleve, IReadOnlyList<StatutEleveApiDto> motifs, ResumeAvantArchivage? resume, IEleveRepository eleves)
    {
        _eleve = eleve;
        _eleves = eleves;
        Motifs = motifs;
        Constats = ConstruireConstats(resume);

        // Un seul motif possible : inutile de le faire choisir. Sinon le choix est volontaire, rien n'est présélectionné.
        if (motifs.Count == 1)
        {
            MotifSelectionne = motifs[0];
        }
    }

    public string Titre => $"Archiver {_eleve.Nom}";

    public string Consigne => "Le dossier restera consultable et pourra être réactivé à tout moment.";

    public IReadOnlyList<StatutEleveApiDto> Motifs { get; }

    /// <summary>Ce que l'utilisateur doit savoir avant de confirmer.</summary>
    public IReadOnlyList<string> Constats { get; }

    public bool ADesConstats => Constats.Count > 0;

    [ObservableProperty]
    public partial StatutEleveApiDto? MotifSelectionne { get; set; }

    [ObservableProperty]
    public partial string? MotifErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    /// <summary>Libellé du motif retenu, lu par l'appelant après une fermeture réussie pour composer le message de succès.</summary>
    public string? MotifRetenu { get; private set; }

    partial void OnMotifSelectionneChanged(StatutEleveApiDto? value) => MotifErreur = null;

    private static IReadOnlyList<string> ConstruireConstats(ResumeAvantArchivage? resume)
    {
        var constats = new List<string>();
        if (resume is null)
        {
            return constats;
        }

        if (!string.IsNullOrWhiteSpace(resume.ClasseNom))
        {
            constats.Add($"Classe actuelle : {resume.ClasseNom}.");
        }

        if (resume.SoldeRestant > 0)
        {
            constats.Add($"Il reste {PresentationFicheEleve.FormaterFcfa(resume.SoldeRestant)} FCFA à régler : l'archivage n'annule pas cette somme.");
        }

        return constats;
    }

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        if (MotifSelectionne is not { } motif)
        {
            MotifErreur = "Choisissez un motif d'archivage.";
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _eleves.ChangerStatutAsync(_eleve.Id, motif.Id, CancellationToken.None);
            MotifRetenu = motif.Libelle;
            Fermer(true);
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            // Ces deux exceptions portent un message écrit pour l'utilisateur (droit refusé, élève introuvable…).
            MessageErreur = $"Impossible d'archiver {_eleve.Nom} : {ex.Message}";
        }
        catch (Exception)
        {
            MessageErreur = $"L'archivage de {_eleve.Nom} n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours)
        {
            Fermer(false);
        }
    }
}
