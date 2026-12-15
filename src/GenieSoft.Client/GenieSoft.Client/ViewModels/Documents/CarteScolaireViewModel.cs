using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Une carte du registre de l'élève, telle que l'écran l'affiche : « Valable », « Remplacée » ou « Perdue », avec sa date d'émission et,
/// si elle n'est plus valable, la date et le motif.</summary>
public sealed record CarteRegistreAffichee(string Numero, string Statut, bool EstValable, string Emission, string? FinValidite);

/// <summary>
/// Alimente CarteScolaireView : la carte d'identité scolaire d'un élève (RAPPORT.md §127.6, lot 2), dessinée comme
/// PLAN/carte-scolaire/maquette-carte-recommandee.png par <see cref="ConstructeurCarteScolaire"/> et DocumentCarteScolaireView — la même page à
/// l'écran, dans le PDF au format de la carte et dans l'image PNG.
///
/// Remplace l'écran de démonstration (deux onglets, élève de secours « Aminata Souleymane », planche de dix élèves inventés, B5 du §127.3) :
/// sans élève sélectionné, l'écran le dit. « Retour à la fiche » rouvre la fiche du même élève (B3 : elle s'ouvrait vide).
///
/// Registre (RAPPORT.md §127.6-D) : la carte est établie à son premier export ou à sa première impression, sous le numéro que l'aperçu montre ;
/// chaque sortie suivante, sous le même numéro, est consignée au journal (réimpression). « Remplacer » (motif obligatoire) et « Déclarer perdue »
/// mettent fin à la carte valable ; la suivante prend le rang suivant. Tout s'écrit sur le poste et part au serveur à la synchronisation.
/// </summary>
public sealed partial class CarteScolaireViewModel : ViewModelBase, IDemandeNavigation, ISuiviExportBulletins
{
    private const string PhraseHorsLigne = "Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.";
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    private readonly IEleveRepository _serviceEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IServicePhotoEleve _servicePhotos;
    private readonly IServiceCartesScolaires _serviceCartes;
    private readonly IServiceVisuelsOfficiels? _serviceVisuels;
    private VisuelsCarte _visuels = VisuelsCarte.Aucun;
    private readonly EleveLigne? _eleveLigne;

    private EleveApiDto? _eleve;
    private ClasseApiDto? _classe;
    private AnneeScolaireApiDto? _annee;
    private EtablissementApiDto? _etablissement;
    private Guid _inscriptionId;
    private string? _cheminPhoto;
    private IReadOnlyList<CarteScolaireLigne> _cartes = [];

    /// <summary>La carte établie par cet écran et pas encore sortie (export annulé ou échoué) : sa prochaine sortie n'est pas une réimpression.</summary>
    private Guid? _carteNonSortie;

    /// <summary>La carte de l'export en cours, de sa préparation à son résultat.</summary>
    private Guid? _carteEnSortie;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherCorps), nameof(AfficherDocument), nameof(AfficherRefus), nameof(PeutExporter))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherCorps), nameof(AfficherDocument), nameof(AfficherRefus), nameof(PeutExporter))]
    public partial string? ErreurChargement { get; set; }

    /// <summary>La carte, telle qu'elle s'affiche, s'exporte et s'imprime ; null tant qu'elle ne peut pas être établie.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherDocument), nameof(PeutExporter))]
    public partial DocumentCarteScolaire? Document { get; set; }

    /// <summary>Pourquoi la carte ne peut pas être établie (date de naissance manquante, nom trop long, mentions officielles absentes).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherRefus))]
    public partial string? RefusCarte { get; set; }

    /// <summary>Le refus se corrige dans Paramètres › Identité : le bouton y mène, au lieu de « Compléter la fiche ».</summary>
    [ObservableProperty]
    public partial bool RefusVersParametres { get; set; }

    /// <summary>« … n'a pas de photo : sa carte aura un cadre vide, pour une photo à coller. »</summary>
    [ObservableProperty]
    public partial string? AvertissementPhoto { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RegistreVide))]
    public partial IReadOnlyList<CarteRegistreAffichee> Registre { get; set; } = [];

    public bool RegistreVide => Registre.Count == 0;

    /// <summary>« Carte n° … établie le … par … », ou le numéro qu'aura la carte à son premier export.</summary>
    [ObservableProperty]
    public partial string? EtatCarte { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutRemplacer), nameof(AfficherRemplacement))]
    public partial bool ACarteValable { get; set; }

    /// <summary>« Taille réelle » : la carte à sa taille d'impression (85,6 × 54 mm) plutôt qu'agrandie à la largeur de l'aperçu.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TexteTaille))]
    public partial bool TailleReelle { get; set; }

    public string TexteTaille => TailleReelle ? "Aperçu agrandi" : "Taille réelle";

    [RelayCommand]
    private void BasculerTailleReelle() => TailleReelle = !TailleReelle;

    /// <summary>L'aperçu et le registre : l'élève est chargé et inscrit (la carte peut encore être refusée, la raison s'affiche à sa place).</summary>
    public bool AfficherCorps => !EstChargement && ErreurChargement is null;

    public bool AfficherDocument => !EstChargement && ErreurChargement is null && Document is not null;

    public bool AfficherRefus => !EstChargement && ErreurChargement is null && RefusCarte is not null;

    /// <summary>Droit d'établir, d'exporter et d'imprimer une carte (RAPPORT.md §127.6-E).</summary>
    public bool PeutEtablir => GardeDroits.Autorise(CodesPermission.CarteScolaireEmettre);

    /// <summary>« Remplacer » et « Déclarer perdue » : le droit de remplacement, une carte valable, et rien d'autre en cours.</summary>
    public bool PeutRemplacer =>
        GardeDroits.Autorise(CodesPermission.CarteScolaireRemplacer) && ACarteValable && !EstOperationEnCours && !EstExportEnCours;

    [ObservableProperty]
    public partial IReadOnlyList<BreadcrumbItem> FilAriane { get; set; }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>« Retour à la fiche » et « Compléter la fiche » : la fiche du même élève (B3 du §127.3 — elle s'ouvrait vide).</summary>
    [RelayCommand]
    private void RetourFiche()
    {
        ContexteFicheEleve.Prochain = _eleveLigne;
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

    /// <summary>« Cartes de toute la classe » (lot 3) : l'écran des cartes de la classe de l'élève.</summary>
    [RelayCommand]
    private void OuvrirCartesClasse()
    {
        ContexteCartesClasse.Prochain = new ContexteCartesClasse(null, _classe?.Id);
        NavigationDemandee?.Invoke(this, "eleves-cartes-classe");
    }

    /// <summary>« Ouvrir Paramètres › Identité » : là où se saisissent les mentions officielles.</summary>
    [RelayCommand]
    private void OuvrirParametres()
    {
        ContexteParametres.OngletInitial = "general";
        NavigationDemandee?.Invoke(this, "parametres");
    }

    // =====================================================================================================
    // Exporter et imprimer : même mécanisme que le bulletin et le certificat (RAPPORT.md §117, §122, §124)
    // =====================================================================================================

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutExporter), nameof(PeutRemplacer))]
    public partial bool EstExportEnCours { get; set; }

    /// <summary>Une écriture du registre (établir, remplacer, déclarer perdue) est en cours.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutExporter), nameof(PeutRemplacer))]
    public partial bool EstOperationEnCours { get; set; }

    [ObservableProperty]
    public partial string? AvancementExport { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    public bool PeutExporter => AfficherDocument && PeutEtablir && !EstExportEnCours && !EstOperationEnCours;

    /// <summary>« Exporter » et « Imprimer » : établit la carte si l'élève n'en a pas encore de valable pour l'année (le numéro est celui de
    /// l'aperçu), puis rend la carte à écrire ; null si rien ne peut sortir, la raison étant alors affichée.</summary>
    public async Task<ExportCarteScolaire?> PreparerExportAsync(FormatExportBulletin format)
    {
        if (!PeutExporter || _eleve is null || _annee is null) return null;

        MessageConfirmation = null;
        MessageErreur = null;
        EstOperationEnCours = true;
        try
        {
            var carte = CarteValable();
            if (carte is null)
            {
                carte = await _serviceCartes.EmettreAsync(_eleve.Id, _inscriptionId, _annee.Id, CancellationToken.None);
                _carteNonSortie = carte.Id;
                await RechargerRegistreAsync();
            }

            if (Document is not { } document) return null;
            _carteEnSortie = carte.Id;
            return ExportDocuments.PourCarte(format, document);
        }
        catch (Exception ex)
        {
            MessageErreur = $"La carte de {ConstructeurCarteScolaire.NomEleve(_eleve)} n'a pas pu être établie. {TraducteurErreurs.VersMessageHumain(ex)}";
            return null;
        }
        finally
        {
            EstOperationEnCours = false;
        }
    }

    public void SignalerAvancement(string? avancement)
    {
        AvancementExport = avancement;
        EstExportEnCours = avancement is not null;
    }

    /// <summary>La carte est sortie : sa première sortie l'établit (le message le dit) ; une sortie suivante est consignée comme réimpression.</summary>
    public void ConfirmerExport(string message)
    {
        MessageErreur = null;
        var carte = _carteEnSortie;
        _carteEnSortie = null;
        if (carte is null)
        {
            MessageConfirmation = message;
            return;
        }

        if (carte == _carteNonSortie)
        {
            _carteNonSortie = null;
            MessageConfirmation = $"{message} La carte n° {NumeroDe(carte.Value)} est établie. {PhraseHorsLigne}";
            return;
        }

        MessageConfirmation = message;
        _ = ConsignerReimpressionAsync(carte.Value);
    }

    public void SignalerEchecExport(string message)
    {
        MessageConfirmation = null;
        var carte = _carteEnSortie;
        _carteEnSortie = null;
        MessageErreur = carte is { } id && id == _carteNonSortie
            ? $"{message} La carte n° {NumeroDe(id)} est établie : elle gardera ce numéro à votre prochain essai."
            : message;
    }

    private async Task ConsignerReimpressionAsync(Guid carteId)
    {
        try
        {
            await _serviceCartes.ConsignerReimpressionAsync(carteId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            MessageErreur = $"La réimpression n'a pas pu être notée au journal. {TraducteurErreurs.VersMessageHumain(ex)}";
        }
    }

    [RelayCommand]
    private void FermerMessage()
    {
        MessageConfirmation = null;
        MessageErreur = null;
    }

    // =====================================================================================================
    // Remplacer, déclarer perdue (RAPPORT.md §127.6-C et F)
    // =====================================================================================================

    /// <summary>Le formulaire du motif est ouvert : remplacement (motif obligatoire) ou perte (motif facultatif).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstSaisieOuverte), nameof(TitreSaisie), nameof(TexteConfirmerSaisie), nameof(EtiquetteMotif),
        nameof(AfficherRemplacement))]
    public partial bool EstSaisieRemplacement { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstSaisieOuverte), nameof(TitreSaisie), nameof(TexteConfirmerSaisie), nameof(EtiquetteMotif),
        nameof(AfficherRemplacement))]
    public partial bool EstSaisiePerte { get; set; }

    /// <summary>« Remplacer » et « Déclarer perdue » ne s'affichent qu'à qui a le droit de remplacement, pour une carte valable.</summary>
    public bool AfficherRemplacement =>
        GardeDroits.Autorise(CodesPermission.CarteScolaireRemplacer) && ACarteValable && !EstSaisieOuverte;

    [ObservableProperty]
    public partial string Motif { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurSaisie { get; set; }

    public bool EstSaisieOuverte => EstSaisieRemplacement || EstSaisiePerte;

    public string TitreSaisie => EstSaisiePerte ? "Déclarer la carte perdue" : "Remplacer la carte";

    public string TexteConfirmerSaisie => EstSaisiePerte ? "Déclarer perdue" : "Remplacer la carte";

    public string EtiquetteMotif => EstSaisiePerte ? "Circonstances (facultatif)" : "Motif du remplacement";

    /// <summary>Longueur maximale du motif, celle du registre.</summary>
    public int LongueurMotifMax => CarteScolaire.LongueurMotifMax;

    [RelayCommand]
    private void DemanderRemplacement() => OuvrirSaisie(perte: false);

    [RelayCommand]
    private void DemanderPerte() => OuvrirSaisie(perte: true);

    [RelayCommand]
    private void AnnulerSaisie()
    {
        EstSaisieRemplacement = false;
        EstSaisiePerte = false;
        ErreurSaisie = null;
    }

    private void OuvrirSaisie(bool perte)
    {
        if (!PeutRemplacer) return;

        Motif = string.Empty;
        ErreurSaisie = null;
        EstSaisiePerte = perte;
        EstSaisieRemplacement = !perte;
    }

    [RelayCommand]
    private async Task ConfirmerSaisieAsync()
    {
        if (!EstSaisieOuverte || CarteValable() is not { } carte || EstOperationEnCours) return;

        var perte = EstSaisiePerte;
        if (!perte && string.IsNullOrWhiteSpace(Motif))
        {
            ErreurSaisie = "Indiquez le motif du remplacement.";
            return;
        }

        ErreurSaisie = null;
        MessageConfirmation = null;
        MessageErreur = null;
        EstOperationEnCours = true;
        try
        {
            string message;
            if (perte)
            {
                await _serviceCartes.DeclarerPerdueAsync(carte.Id, Motif, CancellationToken.None);
                message = $"La carte n° {carte.Numero} est déclarée perdue : elle n'est plus valable. La suivante sera établie à son premier export "
                          + $"ou à sa première impression. {PhraseHorsLigne}";
            }
            else
            {
                var nouvelle = await _serviceCartes.RemplacerAsync(carte.Id, Motif, CancellationToken.None);
                _carteNonSortie = nouvelle.Id;
                message = $"La carte n° {nouvelle.Numero} remplace la n° {carte.Numero}, qui n'est plus valable. {PhraseHorsLigne}";
            }

            await RechargerRegistreAsync();
            EstSaisieRemplacement = false;
            EstSaisiePerte = false;
            MessageConfirmation = message;
        }
        catch (Exception ex)
        {
            ErreurSaisie = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstOperationEnCours = false;
        }
    }

    // =====================================================================================================
    // Chargement
    // =====================================================================================================

    private readonly ITuteurRepository? _serviceTuteurs;
    private readonly IEleveTuteurRepository? _serviceLiensTuteurs;
    private IReadOnlyDictionary<Guid, string> _contacts = new Dictionary<Guid, string>();

    public CarteScolaireViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IServiceCartesScolaires>(),
               ConteneurApplication.Fournisseur.GetService<IServiceVisuelsOfficiels>(),
               ConteneurApplication.Fournisseur.GetService<ITuteurRepository>(),
               ConteneurApplication.Fournisseur.GetService<IEleveTuteurRepository>())
    {
    }

    public CarteScolaireViewModel(
        IEleveRepository serviceEleves, IInscriptionRepository serviceInscriptions, IClasseRepository serviceClasses,
        IAnneeScolaireRepository serviceAnneesScolaires, IEtablissementRepository serviceEtablissement,
        IServicePhotoEleve servicePhotos, IServiceCartesScolaires serviceCartes,
        IServiceVisuelsOfficiels? serviceVisuels = null, ITuteurRepository? serviceTuteurs = null,
        IEleveTuteurRepository? serviceLiensTuteurs = null)
    {
        _serviceTuteurs = serviceTuteurs;
        _serviceLiensTuteurs = serviceLiensTuteurs;
        _serviceEleves = serviceEleves;
        _serviceInscriptions = serviceInscriptions;
        _serviceClasses = serviceClasses;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceEtablissement = serviceEtablissement;
        _servicePhotos = servicePhotos;
        _serviceCartes = serviceCartes;
        _serviceVisuels = serviceVisuels;

        _eleveLigne = ContexteDocumentEleve.Prochain;
        ContexteDocumentEleve.Prochain = null;

        FilAriane = Ariane(_eleveLigne?.Nom);
        _ = ChargerAsync();
    }

    private static IReadOnlyList<BreadcrumbItem> Ariane(string? nomEleve) => string.IsNullOrWhiteSpace(nomEleve)
        ? [new("Élèves", false), new("Carte scolaire", true)]
        : [new("Élèves", false), new(nomEleve, false), new("Carte scolaire", true)];

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (_eleveLigne is null || !SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Aucun élève sélectionné — ouvrez la carte scolaire depuis la fiche d'un élève ou le menu d'une ligne de la liste des élèves.";
            EstChargement = false;
            return;
        }

        if (!PeutEtablir)
        {
            ErreurChargement = GardeDroits.MessageRefus("établir une carte scolaire");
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
            var tacheCartes = _serviceCartes.ObtenirCartesEleveAsync(_eleveLigne.Id, ct);
            var tacheVisuels = _serviceVisuels?.ObtenirAsync(ct) ?? Task.FromResult<IReadOnlyList<VisuelOfficielLigne>>([]);
            await Task.WhenAll(tacheEleves, tacheInscriptions, tacheClasses, tacheAnnees, tacheEtablissement, tacheCartes,
                tacheVisuels);

            var eleve = tacheEleves.Result.FirstOrDefault(e => e.Id == _eleveLigne.Id);
            if (eleve is null)
            {
                ErreurChargement = "Cet élève est introuvable sur ce poste : synchronisez, puis réessayez.";
                return;
            }

            var nomEleve = ConstructeurCarteScolaire.NomEleve(eleve);
            FilAriane = Ariane(nomEleve);
            var inscription = InscriptionDocument.InscriptionRecente(eleve.Id, tacheInscriptions.Result, tacheAnnees.Result);
            var classe = inscription is null ? null : tacheClasses.Result.FirstOrDefault(c => c.Id == inscription.ClasseId);
            var annee = inscription is null ? null : tacheAnnees.Result.FirstOrDefault(a => a.Id == inscription.AnneeScolaireId);
            if (inscription is null || classe is null)
            {
                ErreurChargement = $"{nomEleve} n'est {PreparationCartesScolaires.Accord(eleve, "inscrit")} dans aucune classe : sa carte ne peut pas être établie. "
                                   + "Inscrivez d'abord l'élève.";
                return;
            }

            if (annee is null)
            {
                ErreurChargement = $"L'année scolaire de l'inscription de {nomEleve} est introuvable sur ce poste : synchronisez, puis réessayez.";
                return;
            }

            _eleve = eleve;
            _classe = classe;
            _annee = annee;
            _etablissement = tacheEtablissement.Result;
            _visuels = PreparationCartesScolaires.Visuels(tacheVisuels.Result);
            _contacts = await ContactParentCarte.ChargerAsync(_serviceTuteurs, _serviceLiensTuteurs, ct);
            _inscriptionId = inscription.Id;
            _cheminPhoto = await _servicePhotos.ObtenirAsync(eleve.Id, CancellationToken.None);
            AvertissementPhoto = _cheminPhoto is null
                ? $"{nomEleve} n'a pas de photo : sa carte aura un cadre vide, pour une photo à coller."
                : null;
            AppliquerRegistre(tacheCartes.Result);
        }
        catch (Exception)
        {
            // Base illisible, synchronisation en cours… : jamais le texte technique, toujours la marche à suivre.
            ErreurChargement = $"La carte de {_eleveLigne.Nom} ne peut pas être affichée : ses informations n'ont pas pu être lues sur ce poste. Réessayez.";
        }
        finally
        {
            EstChargement = false;
        }
    }

    private async Task RechargerRegistreAsync()
    {
        if (_eleve is null) return;
        AppliquerRegistre(await _serviceCartes.ObtenirCartesEleveAsync(_eleve.Id, CancellationToken.None));
    }

    /// <summary>Le registre de l'élève, puis la carte : le numéro de sa carte valable pour l'année, sinon celui qu'aura la prochaine.</summary>
    private void AppliquerRegistre(IReadOnlyList<CarteScolaireLigne> cartes)
    {
        _cartes = cartes;
        Registre = cartes.Select(Afficher).ToList();
        if (_eleve is null || _classe is null || _annee is null || _etablissement is null) return;

        var valable = CarteValable();
        // Sans matricule (§221), pas de numéro : la carte est refusée plus bas avec la marche à suivre.
        var numero = valable?.Numero ?? (_eleve.NumeroMatricule is { Length: > 0 } matricule
            ? CarteScolaire.ComposerNumero(matricule, _annee.DateDebut.Year,
                cartes.Where(c => c.AnneeScolaireId == _annee.Id).Select(c => c.Rang).DefaultIfEmpty(0).Max() + 1)
            : "—");
        ACarteValable = valable is not null;
        EtatCarte = valable is null
            ? $"Pas encore établie : la carte n° {numero} sera établie à son premier export ou à sa première impression."
            : $"Carte n° {valable.Numero}, établie le {Date(valable.EmiseLe)}" + (valable.EmisePar is { } par ? $" par {par}." : ".");

        var resultat = ConstructeurCarteScolaire.Construire(
            new EntreeCarteScolaire(_eleve, _classe, _annee, _etablissement, numero, _cheminPhoto, _visuels,
                _contacts.GetValueOrDefault(_eleve.Id)));
        Document = resultat.Document;
        RefusCarte = resultat.Refus;
        RefusVersParametres = resultat.RefusParametres;
    }

    private CarteScolaireLigne? CarteValable() =>
        _annee is null ? null : _cartes.FirstOrDefault(c => c.AnneeScolaireId == _annee.Id && c.Statut == StatutCarteScolaire.Valable);

    private string NumeroDe(Guid carteId) => _cartes.FirstOrDefault(c => c.Id == carteId)?.Numero ?? string.Empty;

    private static string Date(DateTime utc) => utc.ToLocalTime().ToString("d MMMM yyyy", Francais);

    private static CarteRegistreAffichee Afficher(CarteScolaireLigne c)
    {
        var emission = $"Établie le {Date(c.EmiseLe)}" + (c.EmisePar is { } par ? $" par {par}" : string.Empty);
        var fin = c.FinValiditeLe is { } le
            ? $"{(c.Statut == StatutCarteScolaire.Perdue ? "Déclarée perdue" : "Remplacée")} le {Date(le)}"
              + (c.MotifFinValidite is { } motif ? $" : {motif}" : string.Empty)
            : null;
        var statut = c.Statut switch
        {
            StatutCarteScolaire.Valable => "Valable",
            StatutCarteScolaire.Perdue => "Perdue",
            _ => "Remplacée",
        };
        return new CarteRegistreAffichee(c.Numero, statut, c.Statut == StatutCarteScolaire.Valable, emission, fin);
    }
}
