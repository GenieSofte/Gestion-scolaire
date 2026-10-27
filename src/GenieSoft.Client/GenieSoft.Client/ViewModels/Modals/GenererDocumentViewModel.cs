using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Option de type de document générable (ComboBox) — les deux seuls
/// types que l'écran Documents sait produire ; Bulletin/Reçu viennent de
/// leurs modules respectifs (Notes/Finances), jamais de cette modale.
/// <see cref="CodeServeur"/> est la valeur exacte attendue par
/// DocumentGenere.TypeDocument (string libre côté serveur, voir
/// DocumentsGeneresController).</summary>
public sealed record OptionTypeDocumentGenere(string Libelle, string CodeServeur);

/// <summary>
/// Modale "Générer un document" (2026-09-20) — enregistre réellement la
/// génération d'un certificat de scolarité/d'une carte
/// scolaire (POST /api/documents-generes). Cet endpoint ne produit aucun
/// fichier (CheminFichier n'est jamais renseigné côté serveur) : le contenu
/// réellement téléchargeable est reconstruit à la demande côté client par
/// DocumentsViewModel.ConstruireDocumentTexte, pas ici.
/// </summary>
public sealed partial class GenererDocumentViewModel : ModalViewModelBase<bool>
{
    private readonly IDocumentGenereRepository _serviceDocumentsGeneres;

    public IReadOnlyList<EleveApiDto> ElevesDisponibles { get; }

    [ObservableProperty]
    public partial EleveApiDto? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurEleve { get; set; }

    public IReadOnlyList<OptionTypeDocumentGenere> TypesDisponibles { get; } =
    [
        // La carte scolaire ne se « génère » plus ici : elle s'établit dans son registre, avec un numéro (RAPPORT.md §127.6-D, lot 3).
        new("Certificat de scolarité", "certificat_scolarite"),
    ];

    [ObservableProperty]
    public partial OptionTypeDocumentGenere TypeSelectionne { get; set; } = new("Certificat de scolarité", "certificat_scolarite");

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public GenererDocumentViewModel(IReadOnlyList<EleveApiDto> elevesDisponibles, IDocumentGenereRepository serviceDocumentsGeneres)
    {
        _serviceDocumentsGeneres = serviceDocumentsGeneres;
        ElevesDisponibles = elevesDisponibles;
    }

    [RelayCommand]
    private async Task GenererAsync()
    {
        ErreurEleve = EleveSelectionne is null ? "Sélectionnez un élève." : null;
        if (ErreurEleve is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceDocumentsGeneres.CreerDocumentGenereAsync(
                new CreerDocumentGenereApiRequest(EleveSelectionne!.Id, TypeSelectionne.CodeServeur), CancellationToken.None);

            Fermer(true);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or GenieSoft.Domain.Exceptions.DomainException)
        {
            // DomainException couvre notamment le refus de GardeDroits (document_genere.creer) —
            // balayage du 2026-10-24 après le même bug constaté sur ModifierEleveViewModel.
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
