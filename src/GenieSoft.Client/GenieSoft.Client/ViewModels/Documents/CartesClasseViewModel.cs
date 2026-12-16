using System;
using System.Collections.Generic;
using System.ComponentModel;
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
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Un élève de la liste de l'écran « Cartes de la classe » : sa carte préparée et sa case à cocher.</summary>
public sealed partial class LigneCarteClasse : ObservableObject
{
    public LigneCarteClasse(CartePreparee carte) => Carte = carte;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPrete), nameof(EstSansPhoto), nameof(EstIncomplete), nameof(NomAccessible))]
    public partial CartePreparee Carte { get; set; }

    [ObservableProperty]
    public partial bool EstCochee { get; set; } = true;

    public bool EstPrete => Carte.Etat == EtatCartePreparee.Prete;
    public bool EstSansPhoto => Carte.Etat == EtatCartePreparee.SansPhoto;
    public bool EstIncomplete => !Carte.EstExportable;

    /// <summary>« Adam ABDOU, Prête » : le nom de la case pour les lecteurs d'écran.</summary>
    public string NomAccessible => $"{Carte.NomEleve}, {Carte.LibelleEtat}";
}

/// <summary>
/// Alimente CartesClasseView (RAPPORT.md §127.6-C, lot 3) : les cartes d'une classe, ou des élèves cochés dans la liste des élèves, sorties en un fichier
/// (PDF d'une carte par page, planche A4, images dans un ZIP) ou imprimées. Chaque carte est celle du lot 2, préparée par
/// <see cref="PreparationCartesScolaires"/> ; une carte incomplète n'est jamais exportée, et la raison s'affiche.
///
/// Registre (RAPPORT.md §127.6-D) : avant l'écriture du fichier, chaque élève exporté sans carte valable pour l'année reçoit la sienne, sous le numéro
/// que l'aperçu montre ; après un export réussi, la sortie d'une carte qui existait déjà est consignée comme réimpression. Une carte établie dont
/// l'export échoue ou est annulé garde son numéro, et sa sortie suivante n'est pas une réimpression.
/// </summary>
public sealed partial class CartesClasseViewModel : ViewModelBase, IDemandeNavigation, ISuiviExportBulletins
{
    private const string PhraseHorsLigne = "Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.";

    private readonly IEleveRepository _serviceEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IServicePhotoEleve _servicePhotos;
    private readonly IServiceCartesScolaires _serviceCartes;
    private readonly IServiceVisuelsOfficiels? _serviceVisuels;

    private ContexteCartesClasse? _contexte;
    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<ClasseApiDto> _toutesClasses = [];
    private DonneesCartesScolaires? _donnees;

    /// <summary>Photos déjà lues dans la base (data URI), par élève : seulement celles des élèves affichés (RAPPORT.md §127.6, lot 5).</summary>
    private readonly Dictionary<Guid, string> _photos = [];

    /// <summary>Vrai pendant qu'on pose l'année et la classe par le code : leurs changements ne rechargent pas la liste à chaque pas.</summary>
    private bool _misEnPlace;

    /// <summary>Les cartes établies par cet écran et pas encore sorties (export annulé ou échoué) : leur prochaine sortie n'est pas une réimpression.</summary>
    private readonly HashSet<Guid> _cartesNonSorties = [];

    /// <summary>L'export en cours : ses cartes, les élèves écartés (carte incomplète), le nombre de cartes sans photo.</summary>
    private (IReadOnlyList<Guid> Cartes, IReadOnlyList<string> Ecartes, int SansPhoto)? _enSortie;

    public CartesClasseViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IServiceCartesScolaires>(),
               ConteneurApplication.Fournisseur.GetService<IServiceVisuelsOfficiels>())
    {
    }

    public CartesClasseViewModel(
        IEleveRepository serviceEleves, IInscriptionRepository serviceInscriptions, IClasseRepository serviceClasses,
        IAnneeScolaireRepository serviceAnneesScolaires, IEtablissementRepository serviceEtablissement,
        IServicePhotoEleve servicePhotos, IServiceCartesScolaires serviceCartes,
        IServiceVisuelsOfficiels? serviceVisuels = null)
    {
        _serviceEleves = serviceEleves;
        _serviceInscriptions = serviceInscriptions;
        _serviceClasses = serviceClasses;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceEtablissement = serviceEtablissement;
        _servicePhotos = servicePhotos;
        _serviceCartes = serviceCartes;
        _serviceVisuels = serviceVisuels;

        _contexte = ContexteCartesClasse.Prochain;
        ContexteCartesClasse.Prochain = null;
        _ = ChargerAsync();
    }

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } = [new("Élèves", false), new("Cartes scolaires", true)];

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherCorps), nameof(PeutExporter))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherCorps), nameof(PeutExporter))]
    public partial string? ErreurChargement { get; set; }

    public bool AfficherCorps => !EstChargement && ErreurChargement is null;

    /// <summary>Droit d'établir, d'exporter et d'imprimer une carte (RAPPORT.md §127.6-E).</summary>
    public bool PeutEtablir => GardeDroits.Autorise(CodesPermission.CarteScolaireEmettre);

    // =====================================================================================================
    // Choisir l'année, la classe, les élèves
    // =====================================================================================================

    [ObservableProperty]
    public partial IReadOnlyList<AnneeScolaireApiDto> Annees { get; set; } = [];

    [ObservableProperty]
    public partial AnneeScolaireApiDto? AnneeChoisie { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<ClasseApiDto> Classes { get; set; } = [];

    [ObservableProperty]
    public partial ClasseApiDto? ClasseChoisie { get; set; }

    /// <summary>Les élèves viennent de la liste des élèves (cochés), et non d'une classe.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstChoixClasse))]
    public partial bool EstSelectionListe { get; set; }

    public bool EstChoixClasse => !EstSelectionListe;

    [ObservableProperty]
    public partial string? TexteSelectionListe { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LignesAffichees), nameof(ListeVide))]
    public partial IReadOnlyList<LigneCarteClasse> Lignes { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LignesAffichees))]
    public partial string Recherche { get; set; } = string.Empty;

    /// <summary>Les élèves qui répondent à la recherche (nom, matricule ou classe, sans tenir compte des accents ni des majuscules).</summary>
    public IReadOnlyList<LigneCarteClasse> LignesAffichees => string.IsNullOrWhiteSpace(Recherche)
        ? Lignes
        : Lignes.Where(l => Contient(l.Carte.NomEleve) || Contient(l.Carte.Eleve.NumeroMatricule) || Contient(l.Carte.Classe)).ToList();

    public bool ListeVide => Lignes.Count == 0;

    /// <summary>« 38 cartes prêtes · 3 sans photo · 1 incomplète », pour les élèves cochés.</summary>
    public string Resume
    {
        get
        {
            var cochees = Cochees();
            if (Lignes.Count > 0 && cochees.Count == 0) return "Aucun élève coché";
            return PreparationCartesScolaires.Resume(cochees.Select(l => l.Carte).ToList());
        }
    }

    /// <summary>« 12 élèves cochés sur 38 ».</summary>
    public string TexteCompteur
    {
        get
        {
            var n = Cochees().Count;
            return $"{n} élève{(n > 1 ? "s" : string.Empty)} coché{(n > 1 ? "s" : string.Empty)} sur {Lignes.Count}";
        }
    }

    [RelayCommand]
    private void ToutCocher()
    {
        foreach (var ligne in Lignes) ligne.EstCochee = true;
    }

    [RelayCommand]
    private void ToutDecocher()
    {
        foreach (var ligne in Lignes) ligne.EstCochee = false;
    }

    /// <summary>Quitte la sélection de la liste pour choisir une classe.</summary>
    [RelayCommand]
    private void ChoisirUneClasse()
    {
        EstSelectionListe = false;
        _contexte = null;
        ConstruireLignes();
    }

    // =====================================================================================================
    // Aperçu de l'élève choisi
    // =====================================================================================================

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DocumentApercu), nameof(MotifApercu), nameof(AfficherApercu), nameof(AfficherMotif),
        nameof(AfficherCompleterFiche), nameof(AfficherOuvrirParametres), nameof(EtatApercu))]
    public partial LigneCarteClasse? LigneChoisie { get; set; }

    public DocumentCarteScolaire? DocumentApercu => LigneChoisie?.Carte.Document;

    public string? MotifApercu => LigneChoisie?.Carte.Motif;

    /// <summary>« Nouvelle carte : n° … » ou « Carte n° … » de l'élève choisi.</summary>
    public string? EtatApercu => LigneChoisie?.Carte.TexteNumero;

    public bool AfficherApercu => DocumentApercu is not null;

    public bool AfficherMotif => MotifApercu is not null;

    public bool AfficherCompleterFiche => AfficherMotif && LigneChoisie?.Carte.RefusParametres == false;

    public bool AfficherOuvrirParametres => AfficherMotif && LigneChoisie?.Carte.RefusParametres == true;

    [RelayCommand]
    private void CompleterFiche()
    {
        if (LigneChoisie?.Carte.Eleve is not { } e) return;
        ContexteFicheEleve.Prochain = new EleveLigne(
            e.Id, e.Prenom, e.Nom, e.NumeroMatricule, e.Actif, e.DateNaissance ?? default, e.Sexe, e.LieuNaissance, e.EtablissementPrecedent,
            e.PhotoNomFichier, e.Adresse);
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }

    /// <summary>« Ouvrir Paramètres › Identité » : là où se saisissent les mentions officielles.</summary>
    [RelayCommand]
    private void OuvrirParametres()
    {
        ContexteParametres.OngletInitial = "general";
        NavigationDemandee?.Invoke(this, "parametres");
    }

    [RelayCommand]
    private void RetourEleves() => NavigationDemandee?.Invoke(this, "eleves");

    // =====================================================================================================
    // Exporter et imprimer
    // =====================================================================================================

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutExporter))]
    public partial bool EstExportEnCours { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutExporter))]
    public partial bool EstOperationEnCours { get; set; }

    [ObservableProperty]
    public partial string? AvancementExport { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    public bool PeutExporter => AfficherCorps && PeutEtablir && Cochees().Count > 0 && !EstExportEnCours && !EstOperationEnCours;

    // ---------------------------------------------------------------------------------------------------- Avant d'imprimer (§233)

    /// <summary>L'impression qui attend une réponse : des élèves cochés n'ont pas de photo, leur carte sortirait avec un cadre vide.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherVerificationImpression))]
    public partial DispositionCartes? ImpressionEnAttente { get; set; }

    public bool AfficherVerificationImpression => ImpressionEnAttente is not null;

    /// <summary>« 28 cartes prêtes (3 feuilles). »</summary>
    [ObservableProperty]
    public partial string? TitreVerificationImpression { get; set; }

    /// <summary>« 2 élèves sans photo : Hadiza MOUSSA, Mariama SALEY. »</summary>
    [ObservableProperty]
    public partial string? TexteVerificationImpression { get; set; }

    /// <summary>« Imprimer sans eux » n'a de sens que s'il reste une carte prête.</summary>
    [ObservableProperty]
    public partial bool PeutImprimerSansEux { get; set; }

    /// <summary>« Imprimer » : vrai si l'impression peut partir ; faux si des élèves cochés n'ont pas de photo, la question est alors posée.</summary>
    public bool VerifierAvantImpression(DispositionCartes disposition)
    {
        var cochees = Cochees();
        var sansPhoto = cochees.Where(l => l.EstSansPhoto).Select(l => l.Carte.NomEleve).ToList();
        if (sansPhoto.Count == 0) return true;

        var pretes = cochees.Count(l => l.EstPrete);
        var feuilles = (pretes + ExportCartesScolaires.CartesParPlanche - 1) / ExportCartesScolaires.CartesParPlanche;
        TitreVerificationImpression = pretes == 0
            ? "Aucune carte prête."
            : $"{pretes} carte{(pretes > 1 ? "s prêtes" : " prête")}"
              + (disposition == DispositionCartes.PlancheA4 ? $" ({feuilles} feuille{(feuilles > 1 ? "s" : string.Empty)})." : ".");
        TexteVerificationImpression = $"{sansPhoto.Count} élève{(sansPhoto.Count > 1 ? "s" : string.Empty)} sans photo : {string.Join(", ", sansPhoto)}.";
        PeutImprimerSansEux = pretes > 0;
        ImpressionEnAttente = disposition;
        return false;
    }

    /// <summary>« Imprimer sans eux » : décoche les élèves sans photo et rend l'impression qui attendait.</summary>
    public DispositionCartes? ImprimerSansEux()
    {
        var disposition = ImpressionEnAttente;
        foreach (var ligne in Cochees().Where(l => l.EstSansPhoto)) ligne.EstCochee = false;
        ImpressionEnAttente = null;
        return disposition;
    }

    /// <summary>« Imprimer quand même » : les cartes sans photo sortent avec un cadre vide.</summary>
    public DispositionCartes? ImprimerQuandMeme()
    {
        var disposition = ImpressionEnAttente;
        ImpressionEnAttente = null;
        return disposition;
    }

    [RelayCommand]
    private void AnnulerImpression() => ImpressionEnAttente = null;

    /// <summary>« Exporter » et « Imprimer » : établit les cartes manquantes des élèves cochés et prêts, puis rend les cartes à écrire ; null si rien
    /// ne peut sortir, la raison étant alors affichée.</summary>
    public async Task<ExportCartesScolaires?> PreparerExportAsync(FormatExportBulletin format, DispositionCartes disposition)
    {
        if (!PeutExporter || _donnees is null) return null;

        MessageConfirmation = null;
        MessageErreur = null;
        var cochees = Cochees();
        var exportables = cochees.Where(l => l.Carte.EstExportable).ToList();
        if (exportables.Count == 0)
        {
            MessageErreur = "Aucune des cartes cochées n'est prête : complétez les fiches signalées « Incomplète », puis réessayez.";
            return null;
        }

        EstOperationEnCours = true;
        try
        {
            foreach (var ligne in exportables.Where(l => l.Carte.CarteValable is null))
            {
                var carte = ligne.Carte;
                try
                {
                    var etablie = await _serviceCartes.EmettreAsync(carte.Eleve.Id, carte.InscriptionId!.Value, carte.AnneeScolaireId!.Value, CancellationToken.None);
                    _cartesNonSorties.Add(etablie.Id);
                }
                catch (Exception ex)
                {
                    MessageErreur = $"La carte de {carte.NomEleve} n'a pas pu être établie. {TraducteurErreurs.VersMessageHumain(ex)}";
                    await RafraichirRegistreAsync();
                    return null;
                }
            }

            await RafraichirRegistreAsync();
            var sorties = exportables.Where(l => l.Carte.Document is not null && l.Carte.CarteValable is not null).ToList();
            _enSortie = (
                sorties.Select(l => l.Carte.CarteValable!.Id).ToList(),
                cochees.Where(l => !l.Carte.EstExportable).Select(l => l.Carte.NomEleve).ToList(),
                sorties.Count(l => l.Carte.Etat == EtatCartePreparee.SansPhoto));
            return ExportsCartesScolaires.Pour(format, disposition, sorties.Select(l => l.Carte.Document!).ToList(),
                EstSelectionListe ? null : ClasseChoisie?.Nom);
        }
        catch (Exception ex)
        {
            MessageErreur = $"Les cartes n'ont pas pu être préparées. {TraducteurErreurs.VersMessageHumain(ex)}";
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

    /// <summary>Les cartes sont sorties : le message dit combien ont été établies, qui a été écarté et combien n'ont pas de photo ; la sortie des
    /// cartes qui existaient déjà est consignée comme réimpression.</summary>
    public void ConfirmerExport(string message)
    {
        MessageErreur = null;
        if (_enSortie is not { } sortie)
        {
            MessageConfirmation = message;
            return;
        }

        _enSortie = null;
        var etablies = sortie.Cartes.Where(_cartesNonSorties.Contains).ToList();
        var reimprimees = sortie.Cartes.Except(etablies).ToList();
        foreach (var id in etablies) _cartesNonSorties.Remove(id);

        var texte = message;
        if (etablies.Count > 0) texte += etablies.Count == 1 ? " 1 carte établie." : $" {etablies.Count} cartes établies.";
        if (sortie.Ecartes.Count > 0)
        {
            texte += sortie.Ecartes.Count == 1
                ? $" 1 élève écarté, carte incomplète : {sortie.Ecartes[0]}."
                : $" {sortie.Ecartes.Count} élèves écartés, carte incomplète : {string.Join(", ", sortie.Ecartes)}.";
        }

        if (sortie.SansPhoto > 0)
        {
            texte += sortie.SansPhoto == 1 ? " 1 carte sans photo, avec un cadre vide." : $" {sortie.SansPhoto} cartes sans photo, avec un cadre vide.";
        }

        if (etablies.Count > 0) texte += $" {PhraseHorsLigne}";
        MessageConfirmation = texte;
        if (reimprimees.Count > 0) _ = ConsignerReimpressionsAsync(reimprimees);
    }

    public void SignalerEchecExport(string message)
    {
        MessageConfirmation = null;
        var etablies = _enSortie?.Cartes.Count(_cartesNonSorties.Contains) ?? 0;
        _enSortie = null;
        MessageErreur = etablies switch
        {
            0 => message,
            1 => $"{message} La carte établie garde son numéro à votre prochain essai.",
            _ => $"{message} Les {etablies} cartes établies gardent leur numéro à votre prochain essai.",
        };
    }

    private async Task ConsignerReimpressionsAsync(IReadOnlyList<Guid> cartes)
    {
        try
        {
            foreach (var id in cartes) await _serviceCartes.ConsignerReimpressionAsync(id, CancellationToken.None);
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
    // Chargement
    // =====================================================================================================

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Aucune session ouverte : connectez-vous, puis rouvrez les cartes scolaires.";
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
            var tacheCartes = _serviceCartes.ObtenirCartesAsync(ct);
            var tacheVisuels = _serviceVisuels?.ObtenirAsync(ct) ?? Task.FromResult<IReadOnlyList<VisuelOfficielLigne>>([]);
            await Task.WhenAll(tacheEleves, tacheInscriptions, tacheClasses, tacheAnnees, tacheEtablissement, tacheCartes,
                tacheVisuels);

            _eleves = tacheEleves.Result;
            _inscriptions = tacheInscriptions.Result;
            _toutesClasses = tacheClasses.Result.Where(c => !c.EstSupprime).ToList();
            _donnees = new DonneesCartesScolaires(_toutesClasses, tacheAnnees.Result, tacheEtablissement.Result,
                tacheCartes.Result, e => _photos.GetValueOrDefault(e.Id), PreparationCartesScolaires.Visuels(tacheVisuels.Result));

            _misEnPlace = true;
            Annees = tacheAnnees.Result.OrderByDescending(a => a.DateDebut).ToList();
            var classeDuContexte = _contexte?.ClasseId is { } id ? _toutesClasses.FirstOrDefault(c => c.Id == id) : null;
            AnneeChoisie = classeDuContexte is null ? AnneeActive.Pour(Annees, DateTime.Today) ?? Annees.FirstOrDefault() : Annees.FirstOrDefault(a => a.Id == classeDuContexte.AnneeScolaireId);
            PoserClasses(classeDuContexte?.Id);
            EstSelectionListe = _contexte?.Eleves is { Count: > 0 };
            _misEnPlace = false;

            ConstruireLignes();
        }
        catch (Exception)
        {
            // Base illisible, synchronisation en cours… : jamais le texte technique, toujours la marche à suivre.
            ErreurChargement = "Les cartes scolaires ne peuvent pas être affichées : les informations des élèves n'ont pas pu être lues sur ce poste. Réessayez.";
        }
        finally
        {
            _misEnPlace = false;
            EstChargement = false;
        }
    }

    partial void OnAnneeChoisieChanged(AnneeScolaireApiDto? value)
    {
        if (_misEnPlace) return;
        _misEnPlace = true;
        PoserClasses(null);
        _misEnPlace = false;
        ConstruireLignes();
    }

    partial void OnClasseChoisieChanged(ClasseApiDto? value)
    {
        if (!_misEnPlace) ConstruireLignes();
    }

    /// <summary>Les classes de l'année choisie, par nom ; la classe demandée si elle en fait partie, sinon la première.</summary>
    private void PoserClasses(Guid? classeVoulue)
    {
        Classes = AnneeChoisie is null
            ? []
            : _toutesClasses.Where(c => c.AnneeScolaireId == AnneeChoisie.Id)
                .OrderBy(c => c.Nom, StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), CompareOptions.IgnoreCase))
                .ToList();
        ClasseChoisie = Classes.FirstOrDefault(c => c.Id == classeVoulue) ?? Classes.FirstOrDefault();
    }

    /// <summary>Les élèves de la classe choisie (ou de la sélection de la liste), tous cochés, et l'aperçu du premier.</summary>
    private void ConstruireLignes()
    {
        if (_donnees is null) return;

        List<EleveCarteAPreparer> aPreparer;
        if (EstSelectionListe && _contexte?.Eleves is { } ids)
        {
            aPreparer = ids.Distinct()
                .Select(id => _eleves.FirstOrDefault(e => e.Id == id))
                .OfType<EleveApiDto>()
                .Select(e => new EleveCarteAPreparer(e, InscriptionDocument.InscriptionRecente(e.Id, _inscriptions, _donnees.Annees)))
                .ToList();
            TexteSelectionListe = $"{aPreparer.Count} élève{(aPreparer.Count > 1 ? "s choisis" : " choisi")} dans la liste des élèves";
        }
        else if (ClasseChoisie is { } classe && AnneeChoisie is { } annee)
        {
            aPreparer = _inscriptions
                .Where(i => i.ClasseId == classe.Id && i.AnneeScolaireId == annee.Id)
                .Select(i => (Inscription: i, Eleve: _eleves.FirstOrDefault(e => e.Id == i.EleveId)))
                .Where(x => x.Eleve is not null)
                .GroupBy(x => x.Eleve!.Id)
                .Select(g => new EleveCarteAPreparer(g.First().Eleve!, g.First().Inscription))
                .ToList();
        }
        else
        {
            aPreparer = [];
        }

        AppliquerLignes(PreparationCartesScolaires.Preparer(aPreparer, _donnees).Select(c => new LigneCarteClasse(c)).ToList());
        LigneChoisie = Lignes.FirstOrDefault();
        _ = ChargerPhotosAsync(aPreparer.Select(e => e.Eleve.Id).Where(id => !_photos.ContainsKey(id)).ToList());
    }

    /// <summary>Lit les photos des élèves affichés, puis prépare de nouveau leurs cartes (« Sans photo » devient « Prête »).</summary>
    private async Task ChargerPhotosAsync(IReadOnlyCollection<Guid> elevesIds)
    {
        if (elevesIds.Count == 0) return;
        try
        {
            foreach (var (id, photo) in await _servicePhotos.ObtenirPlusieursAsync(elevesIds, CancellationToken.None))
                _photos[id] = photo;
        }
        catch (Exception)
        {
            return; // les cartes gardent le cadre vide, comme pour un élève sans photo
        }

        RepreparerLignes();
    }

    private void RepreparerLignes()
    {
        if (_donnees is null) return;
        var cartes = PreparationCartesScolaires.Preparer(
            Lignes.Select(l => new EleveCarteAPreparer(l.Carte.Eleve, _inscriptions.FirstOrDefault(i => i.Id == l.Carte.InscriptionId))), _donnees);
        foreach (var carte in cartes)
        {
            if (Lignes.FirstOrDefault(l => l.Carte.Eleve.Id == carte.Eleve.Id) is { } ligne) ligne.Carte = carte;
        }

        OnPropertyChanged(nameof(DocumentApercu));
        OnPropertyChanged(nameof(EtatApercu));
        NotifierSelection();
    }

    /// <summary>Relit le registre et prépare à nouveau chaque carte (numéros des cartes établies), en gardant les cases et l'élève choisi.</summary>
    private async Task RafraichirRegistreAsync()
    {
        if (_donnees is null) return;

        _donnees = _donnees with { Cartes = await _serviceCartes.ObtenirCartesAsync(CancellationToken.None) };
        RepreparerLignes();
    }

    private void AppliquerLignes(IReadOnlyList<LigneCarteClasse> lignes)
    {
        foreach (var ancienne in Lignes) ancienne.PropertyChanged -= SurChangementLigne;
        foreach (var ligne in lignes) ligne.PropertyChanged += SurChangementLigne;
        Lignes = lignes;
        NotifierSelection();
    }

    private void SurChangementLigne(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LigneCarteClasse.EstCochee) or nameof(LigneCarteClasse.Carte)) NotifierSelection();
    }

    private void NotifierSelection()
    {
        ImpressionEnAttente = null; // la question portait sur l'ancienne sélection : « Imprimer » la repose
        OnPropertyChanged(nameof(Resume));
        OnPropertyChanged(nameof(TexteCompteur));
        OnPropertyChanged(nameof(PeutExporter));
    }

    private List<LigneCarteClasse> Cochees() => Lignes.Where(l => l.EstCochee).ToList();

    private bool Contient(string? texte) =>
        texte is not null && CultureInfo.GetCultureInfo("fr-FR").CompareInfo.IndexOf(
            texte, Recherche.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
