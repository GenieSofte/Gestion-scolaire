using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente CertificatView : le certificat de scolarité d'un élève (certificat.html, tâche G4).
///
/// Rebranché le 2026-09-21 (refonte Élèves validée) sur le vrai élève consulté (<see cref="ContexteDocumentEleve"/>, posé par
/// ElevesListeViewModel/ElevesFicheViewModel) au lieu d'Aminata Souleymane figée.
///
/// Point 14.4 (2026-10-23, RAPPORT.md §124) : le certificat est maintenant un <see cref="DocumentCertificat"/> construit par
/// <see cref="ConstructeurDocumentCertificat"/> — le signataire, le nom de l'établissement, la ville, la classe, l'année scolaire, le lieu et la date
/// de naissance viennent de l'identité de l'établissement et des inscriptions (plus aucun littéral écrit en dur, plus d'élève de secours) — et le même
/// document s'exporte en PDF ou en Word et s'imprime, par le moteur du bulletin. Un élève sans aucune inscription n'a pas de certificat : le texte
/// attesterait une inscription qui n'existe pas, l'écran le dit.
/// </summary>
public sealed partial class CertificatViewModel : ViewModelBase, IDemandeNavigation, ISuiviExportBulletins
{
    private readonly IEleveRepository _serviceEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly Guid? _eleveId;

    /// <summary>L'élève reçu de la fiche, rendu tel quel à la fiche au retour (sans lui, elle s'ouvrait vide).</summary>
    private readonly EleveLigne? _eleve;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherDocument), nameof(PeutExporter))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherDocument), nameof(PeutExporter))]
    public partial string? ErreurChargement { get; set; }

    /// <summary>Le certificat, tel qu'il s'affiche, s'exporte et s'imprime ; null tant qu'il n'est pas établi.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherDocument), nameof(PeutExporter))]
    public partial DocumentCertificat? Document { get; set; }

    public bool AfficherDocument => !EstChargement && ErreurChargement is null && Document is not null;

    /// <summary>Fil d'Ariane. "Élèves" et le nom de l'élève sont des liens inertes (la vraie navigation entre écrans est hors périmètre) ; seul
    /// le dernier maillon est l'écran courant. Le nom est celui de l'élève consulté, connu dès l'ouverture.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<BreadcrumbItem> FilAriane { get; set; }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>"Retour à la fiche" : la fiche du même élève. Pose <see cref="ContexteFicheEleve"/> avant de naviguer (B3 du RAPPORT.md §127.3 :
    /// sans lui, la fiche s'ouvrait vide).</summary>
    [RelayCommand]
    private void RetourFiche()
    {
        ContexteFicheEleve.Prochain = _eleve;
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }

    /// <summary>Fil d'Ariane : « Élèves » ramène à la liste, le nom de l'élève à sa fiche.</summary>
    [RelayCommand]
    private void MaillonFilAriane(Controls.BreadcrumbItem? maillon)
    {
        if (maillon?.Texte == "Élèves")
        {
            NavigationDemandee?.Invoke(this, "eleves");
        }
        else
        {
            RetourFiche();
        }
    }

    // =====================================================================================================
    // Exporter et imprimer (RAPPORT.md §124) : même mécanisme que l'écran Bulletin (§117, §122)
    // =====================================================================================================

    /// <summary>Un export (PDF, Word ou impression) est en cours : les boutons attendent et l'avancement s'affiche.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutExporter))]
    public partial bool EstExportEnCours { get; set; }

    [ObservableProperty]
    public partial string? AvancementExport { get; set; }

    [ObservableProperty]
    public partial string? MessageErreurExport { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    public bool PeutExporter => AfficherDocument && !EstExportEnCours;

    /// <summary>« Exporter » et « Imprimer » : le certificat affiché, tel quel ; null s'il n'est pas (encore) établi.</summary>
    public ExportCertificat? PreparerExport(FormatExportBulletin format)
    {
        if (!PeutExporter || Document is not { } document) return null;

        MessageConfirmation = null;
        MessageErreurExport = null;
        return ExportDocuments.PourCertificat(format, document);
    }

    public void SignalerAvancement(string? avancement)
    {
        AvancementExport = avancement;
        EstExportEnCours = avancement is not null;
    }

    public void ConfirmerExport(string message)
    {
        MessageErreurExport = null;
        MessageConfirmation = message;
    }

    public void SignalerEchecExport(string message)
    {
        MessageConfirmation = null;
        MessageErreurExport = message;
    }

    [RelayCommand]
    private void FermerMessage()
    {
        MessageConfirmation = null;
        MessageErreurExport = null;
    }

    public CertificatViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>())
    {
    }

    public CertificatViewModel(
        IEleveRepository serviceEleves, IInscriptionRepository serviceInscriptions, IClasseRepository serviceClasses,
        IAnneeScolaireRepository serviceAnneesScolaires, IEtablissementRepository serviceEtablissement)
    {
        _serviceEleves = serviceEleves;
        _serviceInscriptions = serviceInscriptions;
        _serviceClasses = serviceClasses;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceEtablissement = serviceEtablissement;

        var eleve = ContexteDocumentEleve.Prochain;
        ContexteDocumentEleve.Prochain = null;
        _eleveId = eleve?.Id;
        _eleve = eleve;

        FilAriane = Ariane(eleve?.Nom);
        _ = ChargerAsync();
    }

    private static IReadOnlyList<BreadcrumbItem> Ariane(string? nomEleve) => string.IsNullOrWhiteSpace(nomEleve)
        ? [new("Élèves", false), new("Certificat de scolarité", true)]
        : [new("Élèves", false), new(nomEleve, false), new("Certificat de scolarité", true)];

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (_eleveId is null || !SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Aucun élève sélectionné — ouvrez le certificat depuis la fiche d'un élève ou le menu d'une ligne de la liste des élèves.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            var tacheEtablissement = _serviceEtablissement.ObtenirEtablissementAsync(ct);
            await Task.WhenAll(tacheEleves, tacheInscriptions, tacheClasses, tacheAnnees, tacheEtablissement);

            var eleve = tacheEleves.Result.FirstOrDefault(e => e.Id == _eleveId.Value);
            if (eleve is null)
            {
                ErreurChargement = "Cet élève est introuvable.";
                return;
            }

            var (classe, annee) = InscriptionDocument.Recente(eleve.Id, tacheInscriptions.Result, tacheClasses.Result, tacheAnnees.Result);
            if (classe is null)
            {
                ErreurChargement = $"{eleve.Prenom} {eleve.Nom} n'est inscrit(e) dans aucune classe : son certificat de scolarité ne peut pas être établi. "
                                   + "Inscrivez d'abord l'élève.";
                return;
            }

            var visuels = await VisuelsDocuments.ChargerAsync(tacheEtablissement.Result.SignatureNumeriqueCarte, ct);
            var document = ConstructeurDocumentCertificat.Construire(
                new EntreeDocumentCertificat(eleve, classe, annee, tacheEtablissement.Result, DateTime.Today, visuels));
            FilAriane = Ariane($"{eleve.Prenom} {eleve.Nom}");
            Document = document;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }
}
