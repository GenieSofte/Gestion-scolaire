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
using GenieSoft.Domain.Bulletins;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente BulletinView : le bulletin d'un élève, sous la forme de la page A4 de la maquette validée (RAPPORT.md §116,
/// PLAN/Bulletin/maquettes/maquette-college-lycee.png).
///
/// Tous les nombres de la page sont calculés SUR LE POSTE par le moteur du Domaine (<see cref="IServiceApercuBulletin"/>),
/// le même que celui du serveur : notes de classe, composition, moyennes multipliées par le coefficient, rangs ex aequo,
/// statistiques de la classe, moyenne annuelle, assiduité. Le bulletin généré fournit l'élève, la classe, la période,
/// la version, l'appréciation de la direction et la décision. Si sa moyenne enregistrée ne correspond plus au calcul
/// (notes modifiées depuis la génération), un avertissement le dit.
/// Historique : réécrit le 2026-09-20 (identité et notes réelles), corrigé au lot 1 du §114 (retour vers l'origine,
/// précédent / suivant, « 1er / 1re », ex aequo, « Publier » honnête), puis remplacé par la page A4 (§116).
/// « Exporter » (§117) enregistre cette page, ou celles de toute la classe, en PDF ou en Word : le ViewModel prépare les pages,
/// le code-behind choisit le fichier et l'écrit (voir EnregistrementExportBulletins).
/// </summary>
public sealed partial class BulletinViewModel : ViewModelBase, IDemandeNavigation, ISuiviExportBulletins
{
    private readonly IBulletinRepository _serviceBulletins;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IPeriodeNotationRepository _servicePeriodes;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IServiceApercuBulletin _serviceApercu;
    private readonly IServiceDocumentsBulletin _serviceDocuments;
    private readonly IServiceImpayesBulletin? _serviceImpayes;

    /// <summary>Montant échu restant dû par l'élève affiché, si le blocage du bulletin en cas d'impayé s'applique (RAPPORT.md §137).</summary>
    private decimal? _impayeEleve;
    private readonly OrigineBulletin? _origine;
    private readonly IReadOnlyList<(Guid BulletinId, Guid EleveId)> _suite;
    private (Guid BulletinId, Guid EleveId)? _cible;
    private Guid? _bulletinCourant;

    /// <summary>Classe et période du bulletin affiché : « Exporter › Toute la classe » exporte leurs bulletins.</summary>
    private (Guid ClasseId, Guid PeriodeId)? _classePeriode;

    /// <summary>Nom de la période du bulletin affiché (« Semestre 1 »), repris dans le nom du fichier exporté.</summary>
    private string _nomPeriode = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherDocument))]
    [NotifyPropertyChangedFor(nameof(PeutExporter))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherDocument))]
    [NotifyPropertyChangedFor(nameof(PeutExporter))]
    public partial string? ErreurChargement { get; set; }

    /// <summary>La page A4 de l'élève, prête à afficher ; null tant qu'elle n'est pas calculée.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherDocument))]
    [NotifyPropertyChangedFor(nameof(PeutExporter))]
    public partial DocumentBulletin? Document { get; set; }

    /// <summary>La page n'apparaît que remplie : jamais une feuille vide après une panne (E18).</summary>
    public bool AfficherDocument => !EstChargement && ErreurChargement is null && Document is not null;

    /// <summary>Un export (PDF ou Word) est en cours : le menu « Exporter » attend et l'avancement s'affiche.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutExporter))]
    public partial bool EstExportEnCours { get; set; }

    /// <summary>« Préparation des bulletins de la classe… », « Création du PDF : 12 pages sur 28… ».</summary>
    [ObservableProperty]
    public partial string? AvancementExport { get; set; }

    /// <summary>Pourquoi le dernier export n'a pas abouti, en clair ; null sinon.</summary>
    [ObservableProperty]
    public partial string? MessageErreurExport { get; set; }

    /// <summary>On exporte ce qu'on voit : seulement une page affichée, et un export à la fois.</summary>
    public bool PeutExporter => AfficherDocument && !EstExportEnCours;

    /// <summary>Les notes ont changé depuis la génération : la page montre le calcul à jour, la liste l'ancienne moyenne.</summary>
    [ObservableProperty]
    public partial string? AvertissementEcart { get; set; }

    /// <summary>« Ce bulletin ne peut pas être remis… » : l'élève a des échéances échues à régler et le blocage est activé.</summary>
    [ObservableProperty]
    public partial string? AvertissementImpaye { get; set; }

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    public string LibelleRetour { get; }

    [ObservableProperty]
    public partial string TitrePage { get; set; } = "Bulletin";

    /// <summary>« Élève 3 sur 28 » quand le bulletin est ouvert depuis une classe ; vide sinon.</summary>
    [ObservableProperty]
    public partial string PositionAffichee { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NomEleveAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutPublier))]
    public partial bool EstPublie { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursPublication { get; set; }

    /// <summary>« Publier » n'est proposé qu'à qui a le droit, et seulement si le bulletin n'est pas déjà publié (E14).</summary>
    public bool PeutPublier => !EstPublie && GardeDroits.Autorise(CodesPermission.BulletinPublier);

    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    public BulletinViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IBulletinRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeNotationRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IServiceApercuBulletin>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IServiceDocumentsBulletin>(),
               ConteneurApplication.Fournisseur.GetService<IServiceImpayesBulletin>())
    {
    }

    public BulletinViewModel(
        IBulletinRepository serviceBulletins, IEleveRepository serviceEleves, IClasseRepository serviceClasses,
        IPeriodeNotationRepository servicePeriodes, IAnneeScolaireRepository serviceAnneesScolaires,
        IEtablissementRepository serviceEtablissement, IAffectationEnseignantRepository serviceAffectations,
        IEnseignantRepository serviceEnseignants, IServiceApercuBulletin serviceApercu, IServiceDocumentsBulletin serviceDocuments,
        IServiceImpayesBulletin? serviceImpayes = null)
    {
        _serviceImpayes = serviceImpayes;
        _serviceDocuments = serviceDocuments;
        _serviceBulletins = serviceBulletins;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _servicePeriodes = servicePeriodes;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceEtablissement = serviceEtablissement;
        _serviceAffectations = serviceAffectations;
        _serviceEnseignants = serviceEnseignants;
        _serviceApercu = serviceApercu;

        _cible = ContexteBulletin.Prochain;
        _origine = ContexteBulletin.Origine;
        _suite = ContexteBulletin.Suite ?? [];
        ContexteBulletin.Prochain = null;
        ContexteBulletin.Origine = null;
        ContexteBulletin.Suite = null;

        LibelleRetour = _origine is null ? "Retour à la liste des élèves" : $"Retour à {_origine.Libelle}";
        FilAriane = [new(_origine?.Libelle ?? "Élèves", false), new("Bulletin", true)];

        _ = ChargerAsync();
    }

    private int IndexDansSuite => _cible is { } cible ? IndexDe(cible.BulletinId) : -1;

    private int IndexDe(Guid bulletinId)
    {
        for (var i = 0; i < _suite.Count; i++)
            if (_suite[i].BulletinId == bulletinId) return i;
        return -1;
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        MessageConfirmation = null;
        MessageErreurExport = null;
        AvertissementEcart = null;
        AvertissementImpaye = null;
        _impayeEleve = null;
        Document = null;

        if (_cible is null || !SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Aucun bulletin sélectionné. Ouvrez un bulletin depuis Notes & bulletins, onglet « Bulletins ».";
            EstChargement = false;
            return;
        }

        var index = IndexDansSuite;
        PositionAffichee = index >= 0 && _suite.Count > 1 ? $"Élève {index + 1} sur {_suite.Count}" : string.Empty;
        ElevePrecedentCommand.NotifyCanExecuteChanged();
        EleveSuivantCommand.NotifyCanExecuteChanged();

        try
        {
            var ct = CancellationToken.None;
            var bulletin = (await _serviceBulletins.ObtenirBulletinsAsync(null, null, _cible.Value.EleveId, ct))
                .FirstOrDefault(b => b.Id == _cible.Value.BulletinId);
            if (bulletin is null)
            {
                ErreurChargement = "Ce bulletin est introuvable. Il a peut-être été remplacé par une nouvelle version : rouvrez-le depuis la liste.";
                return;
            }

            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tachePeriodes = _servicePeriodes.ObtenirPeriodesNotationAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            var tacheEtablissement = _serviceEtablissement.ObtenirEtablissementAsync(ct);
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheApercu = _serviceApercu.CalculerAsync(bulletin.ClasseId, bulletin.PeriodeId, ct);
            await Task.WhenAll(tacheEleves, tacheClasses, tachePeriodes, tacheAnnees, tacheEtablissement,
                tacheAffectations, tacheEnseignants, tacheApercu);

            var eleve = tacheEleves.Result.FirstOrDefault(e => e.Id == bulletin.EleveId);
            NomEleveAffiche = eleve is not null ? $"{eleve.Prenom} {eleve.Nom}" : "—";
            TitrePage = eleve is not null ? $"Bulletin de {eleve.Prenom} {eleve.Nom}" : "Bulletin";
            EstPublie = bulletin.Statut == StatutBulletinApi.Publie;
            _bulletinCourant = bulletin.Id;
            _classePeriode = (bulletin.ClasseId, bulletin.PeriodeId);

            var apercu = tacheApercu.Result;
            if (!apercu.Resultat.EstCalculable)
            {
                ErreurChargement = ServiceDocumentsBulletin.MessageCoefficientsManquants(
                    apercu.Resultat.MatieresSansCoefficient, "Le bulletin ne peut pas être calculé", "puis rouvrez le bulletin");
                return;
            }

            var calcul = apercu.Resultat.Eleve(bulletin.EleveId);
            if (calcul is null)
            {
                ErreurChargement = "Cet élève n'est plus inscrit dans la classe de ce bulletin : son bulletin ne peut pas être recalculé.";
                return;
            }

            var periode = tachePeriodes.Result.FirstOrDefault(p => p.Id == bulletin.PeriodeId);
            _nomPeriode = periode?.Nom ?? string.Empty;
            Document = ConstructeurDocumentBulletin.Construire(new EntreeDocumentBulletin(
                apercu,
                bulletin.EleveId,
                eleve,
                tacheClasses.Result.FirstOrDefault(c => c.Id == bulletin.ClasseId),
                periode,
                periode is null ? null : tacheAnnees.Result.FirstOrDefault(a => a.Id == periode.AnneeScolaireId),
                tacheEtablissement.Result,
                ServiceDocumentsBulletin.TrouverProfesseurPrincipal(bulletin.ClasseId, tacheAffectations.Result, tacheEnseignants.Result),
                bulletin.Version,
                bulletin.Synthese?.CommentaireDirection,
                bulletin.Synthese?.Decision,
                DateTime.Today,
                await VisuelsDocuments.ChargerAsync(tacheEtablissement.Result.SignatureNumeriqueCarte, CancellationToken.None)));

            AvertissementEcart = MessageEcart(bulletin.Synthese?.MoyenneGenerale, calcul.MoyenneGenerale);

            if (_serviceImpayes is not null
                && (await _serviceImpayes.ElevesBloquesAsync(periode?.AnneeScolaireId, ct)).TryGetValue(bulletin.EleveId, out var du))
            {
                _impayeEleve = du;
                AvertissementImpaye = ServiceImpayesBulletin.MessageEleveBloque(NomEleveAffiche, du);
            }
        }
        catch (Exception ex)
        {
            // Toute panne de lecture (réseau, Api, base locale) a son message, jamais technique (E18).
            ErreurChargement = ex switch
            {
                AppelApiEchoueException => ex.Message,
                ApercuBulletinImpossibleException => ex.Message,
                _ => $"Le bulletin n'a pas pu être chargé. {TraducteurErreurs.VersMessageHumain(ex)}",
            };
            Document = null;
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <summary>Compare la moyenne enregistrée à la génération et la moyenne recalculée (valeurs affichées).</summary>
    private static string? MessageEcart(decimal? enregistree, decimal? calculee)
    {
        var avant = enregistree is { } e ? MoteurBulletin.Format(e) : "—";
        var apres = calculee is { } c ? MoteurBulletin.Format(c) : "—";
        return avant == apres
            ? null
            : $"Les notes ont changé depuis la génération de ce bulletin (moyenne enregistrée : {avant}, recalculée : {apres}). "
              + "La page montre le calcul à jour ; régénérez les bulletins de la classe pour mettre la liste à jour.";
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void Retour()
    {
        _origine?.PreparerRetour?.Invoke();
        NavigationDemandee?.Invoke(this, _origine?.Route ?? "eleves");
    }

    [RelayCommand(CanExecute = nameof(PeutAllerAuPrecedent))]
    private Task ElevePrecedentAsync() => AllerA(IndexDansSuite - 1);

    private bool PeutAllerAuPrecedent() => IndexDansSuite > 0;

    [RelayCommand(CanExecute = nameof(PeutAllerAuSuivant))]
    private Task EleveSuivantAsync() => AllerA(IndexDansSuite + 1);

    private bool PeutAllerAuSuivant() => IndexDansSuite >= 0 && IndexDansSuite < _suite.Count - 1;

    private Task AllerA(int index)
    {
        if (index < 0 || index >= _suite.Count) return Task.CompletedTask;
        _cible = _suite[index];
        return ChargerAsync();
    }

    [RelayCommand]
    private async Task PublierAsync()
    {
        if (_bulletinCourant is not { } bulletinId || !PeutPublier) return;

        MessageConfirmation = null;
        var nom = NomEleveAffiche;
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Publier ce bulletin ?",
            $"Le bulletin de {nom} passera au statut « Publié ». Les familles ne le voient pas encore dans l'application : "
            + "aucun portail n'affiche les bulletins pour le moment. Une nouvelle génération créera une version « Corrigé ».",
            ct => _serviceBulletins.PublierBulletinAsync(bulletinId, null, null, ct),
            texteConfirmer: "Publier");

        if (confirme)
        {
            await ChargerAsync();
            if (ErreurChargement is null)
                MessageConfirmation = $"Le bulletin de {nom} est publié.";
        }
    }

    [RelayCommand]
    private void FermerMessage()
    {
        MessageConfirmation = null;
        MessageErreurExport = null;
    }

    // =====================================================================================================
    // « Exporter » (RAPPORT.md §117) : le ViewModel prépare les pages, le code-behind choisit le fichier et l'écrit
    // =====================================================================================================

    /// <summary>« Exporter › Ce bulletin » : la page affichée, telle quelle ; null si aucune page n'est affichée.</summary>
    public ExportBulletins? PreparerExportEleve(FormatExportBulletin format)
    {
        if (!PeutExporter || Document is not { } page) return null;

        MessageConfirmation = null;
        MessageErreurExport = null;
        if (_impayeEleve is { } du)
        {
            MessageErreurExport = ServiceImpayesBulletin.MessageEleveBloque(NomEleveAffiche, du);
            return null;
        }

        return ExportBulletins.PourEleve(format, page, _nomPeriode);
    }

    /// <summary>« Exporter › Toute la classe » : les bulletins de tous les élèves de la classe pour la période, un par page,
    /// dans l'ordre de la liste de la classe ; null (avec la raison affichée) si l'export est impossible.</summary>
    public async Task<ExportBulletins?> PreparerExportClasseAsync(FormatExportBulletin format)
    {
        if (!PeutExporter || _classePeriode is not { } classePeriode) return null;

        MessageConfirmation = null;
        MessageErreurExport = null;
        SignalerAvancement("Préparation des bulletins de la classe…");
        try
        {
            var pages = await _serviceDocuments.ConstruireClasseAsync(classePeriode.ClasseId, classePeriode.PeriodeId, CancellationToken.None);
            return ExportBulletins.PourClasse(format, pages);
        }
        catch (Exception ex)
        {
            // Toute panne a son message, jamais technique (E18).
            MessageErreurExport = ex is ApercuBulletinImpossibleException or AppelApiEchoueException
                ? ex.Message
                : $"Les bulletins de la classe n'ont pas pu être préparés. {TraducteurErreurs.VersMessageHumain(ex)}";
            return null;
        }
        finally
        {
            SignalerAvancement(null);
        }
    }

    /// <inheritdoc />
    public void SignalerAvancement(string? avancement)
    {
        AvancementExport = avancement;
        EstExportEnCours = avancement is not null;
    }

    /// <inheritdoc />
    public void ConfirmerExport(string message)
    {
        MessageErreurExport = null;
        MessageConfirmation = message;
    }

    /// <inheritdoc />
    public void SignalerEchecExport(string message)
    {
        MessageConfirmation = null;
        MessageErreurExport = message;
    }
}
