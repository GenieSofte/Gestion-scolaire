using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Enregistrer une dépense" — audit équipe pluridisciplinaire dédié à l'interface
/// principale du module Finances (RAPPORT.md) : jusqu'ici, aucune dépense (facture d'eau,
/// d'électricité, travaux…) ne pouvait être tracée dans ce module, qui ne suivait que l'argent
/// qui rentre. Même gabarit et mêmes garde-fous que EnregistrerPaiementViewModel : catégorie et
/// mode de paiement gérés comme des ressources établissement (doublons rejetés, archivables sans
/// quitter la modale pour la catégorie), DomainException catchée, messages personnalisés par
/// action.
/// </summary>
public sealed partial class EnregistrerDepenseViewModel : ModalViewModelBase<bool>
{
    private readonly ICategorieDepenseRepository _serviceCategoriesDepense;
    private readonly IDepenseRepository _serviceDepenses;

    public ObservableCollection<CategorieDepenseApiDto> CategoriesDisponibles { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ArchiverCategorieCommand))]
    public partial CategorieDepenseApiDto? CategorieSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? ErreurCategorie { get; set; }

    [ObservableProperty]
    public partial string NouvelleCategorieNom { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
    public partial bool EstEnCoursAjoutCategorie { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
    public partial bool EstEnCoursArchiverCategorie { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmationCategorie { get; set; }

    /// <summary>Confirmation d'archivage INLINE, jamais une deuxième modale (2026-10-07) :
    /// ServiceModal n'autorise qu'une seule modale active à la fois — ouvrir une
    /// ConfirmationViewModel alors que CETTE modale est déjà la modale active lève
    /// systématiquement InvalidOperationException dans l'application réelle (constaté sur
    /// EnregistrerPaiementViewModel/AssignerFraisViewModel, corrigé partout le même jour).</summary>
    [ObservableProperty]
    public partial bool DemandeConfirmationArchiverCategorie { get; set; }

    public ObservableCollection<ModePaiementApiDto> ModesDisponibles { get; }

    [ObservableProperty]
    public partial ModePaiementApiDto? ModeSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurMode { get; set; }

    [ObservableProperty]
    public partial decimal? Montant { get; set; }

    [ObservableProperty]
    public partial string? ErreurMontant { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateDepense { get; set; } = DateTimeOffset.Now;

    [ObservableProperty]
    public partial string? ErreurDateDepense { get; set; }

    [ObservableProperty]
    public partial string Fournisseur { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurFournisseur { get; set; }

    [ObservableProperty]
    public partial string? ReferenceFacture { get; set; }

    [ObservableProperty]
    public partial string? ErreurReferenceFacture { get; set; }

    [ObservableProperty]
    public partial string? ReferenceJustificatif { get; set; }

    [ObservableProperty]
    public partial string? Description { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public EnregistrerDepenseViewModel(
        IReadOnlyList<CategorieDepenseApiDto> categoriesDepense, IReadOnlyList<ModePaiementApiDto> modesPaiement,
        ICategorieDepenseRepository serviceCategoriesDepense, IDepenseRepository serviceDepenses)
    {
        _serviceCategoriesDepense = serviceCategoriesDepense;
        _serviceDepenses = serviceDepenses;

        // Un salaire ne passe que par « Payer » (onglet Salaires), qui garantit l'enseignant et le mois (spec 2026-11-03).
        CategoriesDisponibles = new ObservableCollection<CategorieDepenseApiDto>(
            categoriesDepense.Where(c => !c.EstArchive && c.Id != GenieSoft.Domain.Entities.CategorieDepense.IdSalairesEnseignants));
        CategorieSelectionnee = CategoriesDisponibles.FirstOrDefault();

        ModesDisponibles = new ObservableCollection<ModePaiementApiDto>(modesPaiement.Where(m => !m.EstArchive));
        ModeSelectionne = ModesDisponibles.FirstOrDefault();
    }

    private static string NormaliserPourComparaison(string valeur) => string.Join(' ', valeur.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    [RelayCommand]
    private async Task AjouterCategorieAsync()
    {
        if (string.IsNullOrWhiteSpace(NouvelleCategorieNom))
        {
            ErreurCategorie = "Entrez un nom avant d'ajouter.";
            return;
        }

        var nom = NouvelleCategorieNom.Trim();
        // La catégorie système est retirée de la liste : sans ce contrôle, on pouvait en créer une homonyme, sans enseignant ni mois.
        if (NormaliserPourComparaison(nom) == NormaliserPourComparaison(GenieSoft.Domain.Entities.CategorieDepense.NomSalairesEnseignants))
        {
            ErreurCategorie = $"« {GenieSoft.Domain.Entities.CategorieDepense.NomSalairesEnseignants} » est réservé aux salaires, payés depuis l'onglet Salaires. Choisissez un autre nom.";
            return;
        }

        if (CategoriesDisponibles.Any(c => NormaliserPourComparaison(c.Nom) == NormaliserPourComparaison(nom)))
        {
            ErreurCategorie = $"Une catégorie nommée « {nom} » existe déjà — sélectionnez-la dans la liste.";
            return;
        }

        ErreurCategorie = null;
        MessageConfirmationCategorie = null;
        EstEnCoursAjoutCategorie = true;
        try
        {
            var id = await _serviceCategoriesDepense.CreerCategorieDepenseAsync(new CreerCategorieDepenseApiRequest(nom), CancellationToken.None);

            var nouvelle = new CategorieDepenseApiDto(id, nom, Systeme: false, EtablissementId: null);
            CategoriesDisponibles.Add(nouvelle);
            CategorieSelectionnee = nouvelle;
            NouvelleCategorieNom = string.Empty;
            MessageConfirmationCategorie = $"Catégorie « {nom} » ajoutée.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurCategorie = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurCategorie = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurCategorie = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutCategorie = false;
        }
    }

    private bool PeutArchiverCategorie => CategorieSelectionnee is not null && !CategorieSelectionnee.Systeme;

    [RelayCommand(CanExecute = nameof(PeutArchiverCategorie))]
    private void ArchiverCategorie() => DemandeConfirmationArchiverCategorie = true;

    [RelayCommand]
    private void AnnulerArchiverCategorie() => DemandeConfirmationArchiverCategorie = false;

    [RelayCommand(CanExecute = nameof(PeutArchiverCategorie))]
    private async Task ConfirmerArchiverCategorieAsync()
    {
        if (CategorieSelectionnee is not { } categorie) return;

        DemandeConfirmationArchiverCategorie = false;
        EstEnCoursArchiverCategorie = true;
        try
        {
            await _serviceCategoriesDepense.ArchiverCategorieDepenseAsync(categorie.Id, CancellationToken.None);
            CategoriesDisponibles.Remove(categorie);
            CategorieSelectionnee = CategoriesDisponibles.FirstOrDefault();
            MessageConfirmationCategorie = $"Catégorie « {categorie.Nom} » archivée.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurCategorie = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurCategorie = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurCategorie = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursArchiverCategorie = false;
        }
    }

    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");

    private bool PeutEnregistrer => !EstEnCours && !EstEnCoursAjoutCategorie && !EstEnCoursArchiverCategorie;

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task EnregistrerAsync()
    {
        ErreurCategorie = CategorieSelectionnee is null ? "Sélectionnez une catégorie." : null;
        ErreurMode = ModeSelectionne is null ? "Sélectionnez un mode de paiement." : null;
        ErreurMontant = Montant is null or <= 0
            ? "Le montant doit être strictement positif."
            : Montant > 9_999_999_999.99m ? "Le montant ne peut pas dépasser 9 999 999 999,99." : null;
        ErreurDateDepense = DateDepense is null
            ? "La date de la dépense est obligatoire."
            : DateDepense.Value.Date > DateTimeOffset.Now.Date.AddDays(1) ? "La date de la dépense ne peut pas être dans le futur." : null;
        ErreurFournisseur = string.IsNullOrWhiteSpace(Fournisseur)
            ? "Le fournisseur ou bénéficiaire est obligatoire."
            : Fournisseur.Trim().Length > 150 ? "Le fournisseur ne peut pas dépasser 150 caractères." : null;
        ErreurReferenceFacture = ReferenceFacture is { Length: > 50 } ? "La référence de facture ne peut pas dépasser 50 caractères." : null;

        if (ErreurCategorie is not null || ErreurMode is not null || ErreurMontant is not null || ErreurDateDepense is not null
            || ErreurFournisseur is not null || ErreurReferenceFacture is not null)
            return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceDepenses.CreerDepenseAsync(
                new CreerDepenseApiRequest(
                    CategorieSelectionnee!.Id, ModeSelectionne!.Id, Montant!.Value, DateDepense!.Value.DateTime,
                    Fournisseur.Trim(), string.IsNullOrWhiteSpace(ReferenceFacture) ? null : ReferenceFacture.Trim(),
                    string.IsNullOrWhiteSpace(ReferenceJustificatif) ? null : ReferenceJustificatif.Trim(),
                    string.IsNullOrWhiteSpace(Description) ? null : Description.Trim()),
                CancellationToken.None);

            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (DomainException ex)
        {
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
