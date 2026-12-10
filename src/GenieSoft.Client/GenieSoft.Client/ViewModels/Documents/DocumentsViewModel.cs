using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Enums;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Option du filtre de type (ComboBox de la barre d'outils) — "Tous
/// les types" (Valeur nulle) ou l'un des quatre <see cref="TypeDocument"/>.</summary>
public sealed record OptionFiltreType(string Libelle, TypeDocument? Valeur);

/// <summary>
/// Alimente DocumentsView : le répertoire réel de tout ce que l'établissement
/// a généré — réécriture complète du 2026-09-20 (recommandation UX/UI
/// validée), remplaçant les 7 lignes figées et la recherche/le tri purement
/// visuels de la première transcription.
///
/// Agrège trois sources déjà réelles/à brancher : Reçus (GET /api/recus),
/// Bulletins publiés (GET /api/bulletins, filtrés sur Statut == Publie — un
/// brouillon n'est pas encore un document), et Documents générés
/// (GET /api/documents-generes, nouveau ServiceDocumentsGeneres) pour les
/// certificats. "Générer un document" ouvre une modale qui enregistre
/// réellement l'évènement (POST /api/documents-generes) ; le certificat
/// s'exporte en PDF ou en Word, ou s'imprime (RAPPORT.md §124).
///
/// Le registre des cartes scolaires (RAPPORT.md §127.6-D, lot 3) y figure
/// aussi, filtre « Cartes scolaires » : chaque carte, valable, remplacée ou
/// perdue. "Voir" (Bulletin, Reçu, Carte) navigue vers l'écran réel.
/// </summary>
public partial class DocumentsViewModel : ViewModelBase, IDemandeNavigation, ISuiviExportBulletins
{
    // Actions affichées selon les droits (2026-10-30), mêmes droits que les services locaux.
    public bool PeutGenerer { get; } = GardeDroits.Autorise(CodesPermission.DocumentGenereCreer);
    public bool PeutSupprimer { get; } = GardeDroits.Autorise(CodesPermission.DocumentGenereSupprimer);

    /// <summary>Taille de page de LignesAffichees — la liste complète est déjà chargée en mémoire
    /// (offline-first), paginer n'est qu'une découpe locale — même convention que
    /// FinancesViewModel/UtilisateursListeViewModel (audit 2026-10-07).</summary>
    private const int TaillePage = 20;

    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IRecuRepository _serviceRecus;
    private readonly IBulletinRepository _serviceBulletins;
    private readonly IPeriodeNotationRepository _servicePeriodes;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IDocumentGenereRepository _serviceDocumentsGeneres;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IServiceCartesScolaires _serviceCartes;

    private static readonly Dictionary<string, TypeDocument> _typesGeneresConnus = new()
    {
        // Le type « Attestation » n'existe plus (Point 14.3, RAPPORT.md §124) : les documents déjà générés avec l'ancien code restent
        // visibles, comme des certificats, plutôt que de disparaître en silence de l'écran (et un poste pas encore mis à jour peut en
        // synchroniser de nouveaux). Plus aucun écran n'en crée.
        ["attestation_scolarite"] = TypeDocument.Certificat,
        ["certificat_scolarite"] = TypeDocument.Certificat,
        ["carte_scolaire"] = TypeDocument.CarteScolaire,
    };

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private Dictionary<Guid, ClasseApiDto> _classesParId = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<RecuApiDto> _recus = [];
    private IReadOnlyList<BulletinApiDto> _bulletins = [];
    private Dictionary<Guid, PeriodeNotationApiDto> _periodesParId = [];
    private Dictionary<Guid, AnneeScolaireApiDto> _anneesParId = [];
    private IReadOnlyList<DocumentGenereApiDto> _documentsGeneres = [];
    private IReadOnlyList<CarteScolaireLigne> _cartes = [];
    private List<DocumentLigne> _lignesCompletes = [];

    private string _colonneTri = "date";
    private bool _triDescendant = true;

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    [NotifyPropertyChangedFor(nameof(TableauVisible))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    [NotifyPropertyChangedFor(nameof(TableauVisible))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    public ObservableCollection<DocumentLigne> Lignes { get; } = [];

    /// <summary>Sous-ensemble paginé de <see cref="Lignes"/> — c'est cette collection que l'ItemsSource de la
    /// ListBox lie (audit 2026-10-07, pagination ajoutée).</summary>
    public ObservableCollection<DocumentLigne> LignesAffichees { get; } = [];

    public string TexteEyebrow => $"{_lignesCompletes.Count} document(s) généré(s)";

    public string TexteTotal => $"{_lignesCompletes.Count} document(s) au total";

    [ObservableProperty]
    public partial int PageActuelle { get; set; } = 1;

    [ObservableProperty]
    public partial int NombreDePages { get; set; } = 1;

    [ObservableProperty]
    public partial string TexteAffichage { get; set; } = string.Empty;

    /// <summary>Confirmation après "Générer un document"/"Supprimer" (audit 2026-10-07) — même mécanisme
    /// qu'EnseignantsListeViewModel/MatieresListeViewModel/StagesListeViewModel. Remise à null au rechargement
    /// suivant.</summary>
    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    /// <summary>Message d'échec d'une action de téléchargement (ligne ou sélection groupée) — posé par le
    /// code-behind (StorageProvider), jamais par le ViewModel lui-même (audit 2026-10-07 : ces deux actions
    /// n'avaient jusqu'ici aucune gestion d'erreur visible).</summary>
    [ObservableProperty]
    public partial string? MessageErreurAction { get; set; }

    /// <summary>« Création du PDF… » pendant l'export d'un certificat ; null quand il est fini (RAPPORT.md §124).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstExportEnCours))]
    public partial string? AvancementExport { get; set; }

    public bool EstExportEnCours => AvancementExport is not null;

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    public IReadOnlyList<OptionFiltreType> OptionsFiltreType { get; } =
    [
        new("Tous les types", null),
        new("Bulletins", TypeDocument.Bulletin),
        new("Reçus", TypeDocument.Recu),
        new("Certificats", TypeDocument.Certificat),
        new("Cartes scolaires", TypeDocument.CarteScolaire),
    ];

    [ObservableProperty]
    public partial OptionFiltreType OptionFiltreTypeSelectionnee { get; set; } = new("Tous les types", null);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    [NotifyPropertyChangedFor(nameof(TableauVisible))]
    [NotifyPropertyChangedFor(nameof(TexteCompteur))]
    public partial int NombreLignes { get; set; }

    public string TexteCompteur => $"{NombreLignes} sur {_lignesCompletes.Count}";

    /// <summary>Aucune ligne à afficher alors que le chargement a réussi —
    /// soit rien n'a encore été généré (installation neuve), soit la
    /// recherche/le filtre en cours ne retient rien.</summary>
    public bool EstVide => EstPret && NombreLignes == 0;

    public bool TableauVisible => EstPret && NombreLignes > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    public bool BarreSelectionVisible => NombreSelectionnes > 0;
    public string TexteSelection => $"{NombreSelectionnes} document(s) sélectionné(s)";

    public bool ToutSelectionne
    {
        get => LignesAffichees.Count > 0 && LignesAffichees.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in LignesAffichees) ligne.EstSelectionne = value;
        }
    }

    /// <summary>Câblage local (2026-09-22, Phase 1 de la feuille de route hors-ligne ; complété 2026-09-30,
    /// RAPPORT.md §33) : Élèves, Classes, Inscriptions, Reçus, Bulletins, Périodes de notation, Années scolaires et
    /// Documents générés passent tous désormais par SQLite local — les 8 dépendances de cet écran ont chacune leur
    /// repository local, plus aucune dépendance HTTP directe ici.</summary>
    public DocumentsViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IRecuRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IBulletinRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeNotationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IDocumentGenereRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IServiceCartesScolaires>())
    {
    }

    public DocumentsViewModel(
        IEleveRepository serviceEleves, IClasseRepository serviceClasses, IInscriptionRepository serviceInscriptions,
        IRecuRepository serviceRecus, IBulletinRepository serviceBulletins, IPeriodeNotationRepository servicePeriodes,
        IAnneeScolaireRepository serviceAnneesScolaires, IDocumentGenereRepository serviceDocumentsGeneres,
        IEtablissementRepository serviceEtablissement, IServiceCartesScolaires serviceCartes)
    {
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _serviceRecus = serviceRecus;
        _serviceBulletins = serviceBulletins;
        _servicePeriodes = servicePeriodes;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceDocumentsGeneres = serviceDocumentsGeneres;
        _serviceEtablissement = serviceEtablissement;
        _serviceCartes = serviceCartes;

        _ = ChargerDonneesInitialesAsync();
    }

    private async Task ChargerDonneesInitialesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        MessageConfirmation = null;
        MessageErreurAction = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les documents.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheRecus = _serviceRecus.ObtenirRecusAsync(ct);
            var tacheBulletins = _serviceBulletins.ObtenirBulletinsAsync(null, null, null, ct);
            var tachePeriodes = _servicePeriodes.ObtenirPeriodesNotationAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            var tacheDocumentsGeneres = _serviceDocumentsGeneres.ObtenirDocumentsGeneresAsync(ct);
            var tacheCartes = _serviceCartes.ObtenirCartesAsync(ct);
            await Task.WhenAll(
                tacheEleves, tacheClasses, tacheInscriptions, tacheRecus, tacheBulletins,
                tachePeriodes, tacheAnnees, tacheDocumentsGeneres, tacheCartes);

            _eleves = tacheEleves.Result;
            _classesParId = tacheClasses.Result.ToDictionary(c => c.Id);
            _inscriptions = tacheInscriptions.Result;
            _recus = tacheRecus.Result;
            _bulletins = tacheBulletins.Result;
            _periodesParId = tachePeriodes.Result.ToDictionary(p => p.Id);
            _anneesParId = tacheAnnees.Result.ToDictionary(a => a.Id);
            _documentsGeneres = tacheDocumentsGeneres.Result;
            _cartes = tacheCartes.Result;

            RafraichirLignes();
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

    private (string NomEleve, string Matricule, string Classe) ResoudreEleve(Guid eleveId)
    {
        var eleve = _eleves.FirstOrDefault(e => e.Id == eleveId);
        var inscription = _inscriptions.FirstOrDefault(i => i.EleveId == eleveId);
        var classe = inscription is not null ? _classesParId.GetValueOrDefault(inscription.ClasseId) : null;
        return (eleve is not null ? $"{eleve.Prenom} {eleve.Nom}" : "—", eleve?.NumeroMatricule ?? "—", classe?.Nom ?? "—");
    }

    /// <summary>Reconstruit _lignesCompletes en agrégeant les trois sources
    /// réelles — voir la remarque de tête sur le choix de filtrer les
    /// bulletins sur Statut == Publie.</summary>
    private void RafraichirLignes()
    {
        var lignes = new List<DocumentLigne>();

        foreach (var recu in _recus)
        {
            var (nomEleve, matricule, classe) = ResoudreEleve(recu.EleveId);
            lignes.Add(new DocumentLigne(
                recu.Id, recu.EleveId, null, recu.Id, $"Reçu N° {recu.NumeroRecu}", "RE", TypeDocument.Recu,
                nomEleve, matricule, classe, recu.DateEmission, FormaterDate(recu.DateEmission)));
        }

        foreach (var bulletin in _bulletins.Where(b => b.Statut == StatutBulletinApi.Publie))
        {
            if (!_periodesParId.TryGetValue(bulletin.PeriodeId, out var periode)) continue;
            var annee = _anneesParId.GetValueOrDefault(periode.AnneeScolaireId);
            var titre = annee is not null ? $"Bulletin {periode.Nom} {annee.Libelle}" : $"Bulletin {periode.Nom}";
            var (nomEleve, matricule, classe) = ResoudreEleve(bulletin.EleveId);
            lignes.Add(new DocumentLigne(
                bulletin.Id, bulletin.EleveId, bulletin.Id, null, titre, "BU", TypeDocument.Bulletin,
                nomEleve, matricule, classe, periode.DateFin, FormaterDate(periode.DateFin)));
        }

        foreach (var document in _documentsGeneres)
        {
            if (!_typesGeneresConnus.TryGetValue(document.TypeDocument, out var type)) continue;
            var (titre, initiales) = LibelleEtInitiales(type);
            var (nomEleve, matricule, classe) = ResoudreEleve(document.EleveId);
            lignes.Add(new DocumentLigne(
                document.Id, document.EleveId, null, null, titre, initiales, type,
                nomEleve, matricule, classe, document.GenereLe, FormaterDate(document.GenereLe)));
        }

        // Le registre des cartes scolaires (RAPPORT.md §127.6-D, lot 3) : chaque carte, valable ou non, avec la classe de son année.
        foreach (var carte in _cartes)
        {
            var (nomEleve, matricule, _) = ResoudreEleve(carte.EleveId);
            var inscription = _inscriptions.FirstOrDefault(i => i.EleveId == carte.EleveId && i.AnneeScolaireId == carte.AnneeScolaireId);
            var classe = inscription is not null ? _classesParId.GetValueOrDefault(inscription.ClasseId)?.Nom ?? "—" : "—";
            var statut = carte.Statut switch
            {
                StatutCarteScolaire.Valable => "Valable",
                StatutCarteScolaire.Perdue => "Perdue",
                _ => "Remplacée",
            };
            lignes.Add(new DocumentLigne(
                carte.Id, carte.EleveId, null, null, $"Carte n° {carte.Numero} · {statut}", "CA", TypeDocument.CarteScolaire,
                nomEleve, matricule, classe, carte.EmiseLe, FormaterDate(carte.EmiseLe.ToLocalTime()),
                carte.EmisePar is { } par ? $"Établie par {par}" : null, estRegistreCarte: true));
        }

        foreach (var ligne in lignes)
        {
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(DocumentLigne.EstSelectionne)) RecalculerSelection();
            };
        }

        _lignesCompletes = lignes;
        OnPropertyChanged(nameof(TexteEyebrow));
        OnPropertyChanged(nameof(TexteTotal));
        AppliquerFiltreEtTri();
    }

    private void AppliquerFiltreEtTri()
    {
        IEnumerable<DocumentLigne> requete = _lignesCompletes;

        if (OptionFiltreTypeSelectionnee.Valeur is { } typeFiltre)
            requete = requete.Where(l => l.Type == typeFiltre);

        if (!string.IsNullOrWhiteSpace(TermeRecherche))
        {
            var terme = TermeRecherche.Trim();
            requete = requete.Where(l =>
                l.Nom.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.NomEleve.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.Matricule.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.TypeLibelle.Contains(terme, StringComparison.OrdinalIgnoreCase));
        }

        requete = _colonneTri switch
        {
            "eleve" => _triDescendant ? requete.OrderByDescending(l => l.NomEleve) : requete.OrderBy(l => l.NomEleve),
            _ => _triDescendant ? requete.OrderByDescending(l => l.DateValeur) : requete.OrderBy(l => l.DateValeur),
        };

        Lignes.Clear();
        foreach (var ligne in requete) Lignes.Add(ligne);

        var total = Lignes.Count;
        NombreDePages = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        if (PageActuelle > NombreDePages) PageActuelle = NombreDePages;
        if (PageActuelle < 1) PageActuelle = 1;

        LignesAffichees.Clear();
        foreach (var ligne in Lignes.Skip((PageActuelle - 1) * TaillePage).Take(TaillePage))
            LignesAffichees.Add(ligne);

        NombreLignes = total;
        TexteAffichage = total == 0
            ? "Aucun document ne correspond à ces critères"
            : $"Affichage de {(PageActuelle - 1) * TaillePage + 1} à {Math.Min(PageActuelle * TaillePage, total)} sur {total} document(s)";
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    partial void OnTermeRechercheChanged(string value)
    {
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    partial void OnOptionFiltreTypeSelectionneeChanged(OptionFiltreType value)
    {
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    [RelayCommand]
    private void TrierPar(string colonne)
    {
        if (_colonneTri == colonne) _triDescendant = !_triDescendant;
        else { _colonneTri = colonne; _triDescendant = colonne is "date"; }
        AppliquerFiltreEtTri();
    }

    [RelayCommand(CanExecute = nameof(PeutPagePrecedente))]
    private void PagePrecedente()
    {
        PageActuelle--;
        AppliquerFiltreEtTri();
    }

    private bool PeutPagePrecedente() => PageActuelle > 1;

    [RelayCommand(CanExecute = nameof(PeutPageSuivante))]
    private void PageSuivante()
    {
        PageActuelle++;
        AppliquerFiltreEtTri();
    }

    private bool PeutPageSuivante() => PageActuelle < NombreDePages;

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <summary>Bouton d'en-tête "Générer un document" : ouvre la modale qui
    /// enregistre réellement l'évènement (POST /api/documents-generes) puis
    /// recharge tout l'écran — pas seulement _documentsGeneres (audit
    /// 2026-10-07 : corrige le cache élèves/reçus/bulletins potentiellement
    /// périmé si un autre écran a modifié ces données en parallèle) — et
    /// affiche un message de succès personnalisé.</summary>
    [RelayCommand]
    private async Task GenererDocumentAsync()
    {
        var vm = new GenererDocumentViewModel(_eleves, _serviceDocumentsGeneres);
        var cree = await ServiceModal.Instance.OuvrirAsync(vm);
        if (cree == true)
        {
            await ChargerDonneesInitialesAsync();
            MessageConfirmation = "Le document a été généré avec succès.";
        }
    }

    /// <summary>"Supprimer" (Certificat/CarteScolaire uniquement, voir
    /// DocumentLigne.EstTelechargeable) : suppression définitive avec confirmation, jamais pour un
    /// Reçu/Bulletin (gérés depuis leur module d'origine — Finances/Notes, voir la remarque de tête
    /// de ce fichier). Même mécanisme que MatieresListeViewModel.ArchiverAsync.</summary>
    [RelayCommand]
    private async Task SupprimerAsync(DocumentLigne ligne)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Supprimer ce document ?",
            $"« {ligne.Nom} » sera définitivement supprimé pour {ligne.NomEleve}. Cette action est irréversible.",
            ct => _serviceDocumentsGeneres.SupprimerDocumentGenereAsync(ligne.Id, ct),
            texteConfirmer: "Supprimer",
            destructif: true);

        if (confirme)
        {
            var nom = ligne.Nom;
            _documentsGeneres = await _serviceDocumentsGeneres.ObtenirDocumentsGeneresAsync(CancellationToken.None);
            RafraichirLignes();
            MessageConfirmation = $"« {nom} » a été supprimé.";
        }
    }

    /// <summary>"Voir" (voir DocumentLigne.EstConsultable) : pose le contexte de navigation attendu par RecuViewModel, BulletinViewModel ou
    /// CarteScolaireViewModel, puis navigue.</summary>
    [RelayCommand]
    private void Voir(DocumentLigne ligne)
    {
        switch (ligne.Type)
        {
            case TypeDocument.Recu when ligne.RecuId is { } recuId:
                ContexteRecu.Ouvrir(recuId, new OrigineNavigation("documents", "Documents"));
                NavigationDemandee?.Invoke(this, "recu");
                break;
            case TypeDocument.Bulletin when ligne.BulletinId is { } bulletinId:
                ContexteBulletin.Ouvrir((bulletinId, ligne.EleveId), new OrigineBulletin("documents", "Documents"));
                NavigationDemandee?.Invoke(this, "bulletin");
                break;
            case TypeDocument.CarteScolaire when _eleves.FirstOrDefault(e => e.Id == ligne.EleveId) is { } e:
                // La carte de l'élève (lot 2) : l'imprimer à nouveau, la remplacer ou la déclarer perdue s'y fait.
                ContexteDocumentEleve.Prochain = new EleveLigne(
                    e.Id, e.Prenom, e.Nom, e.NumeroMatricule, e.Actif, e.DateNaissance ?? default, e.Sexe, e.LieuNaissance, e.EtablissementPrecedent,
                    e.PhotoNomFichier, e.Adresse);
                NavigationDemandee?.Invoke(this, "eleves-carte-scolaire");
                break;
        }
    }

    /// <summary>« Télécharger » (PDF ou Word) ou « Imprimer » d'une ligne Certificat (Point 14.4, RAPPORT.md §124) : écrit le certificat de scolarité
    /// de l'élève de la ligne, par le même moteur que le bulletin. Le certificat n'est jamais stocké : il est refait à la demande, d'après l'identité
    /// de l'établissement et l'inscription la plus récente de l'élève. Null quand il ne peut pas être établi (élève introuvable, plus aucune
    /// inscription, panne) : la raison est alors dans <see cref="MessageErreurAction"/>.</summary>
    public async Task<ExportCertificat?> PreparerExportCertificatAsync(DocumentLigne ligne, FormatExportBulletin format)
    {
        MessageErreurAction = null;
        MessageConfirmation = null;
        try
        {
            var eleve = _eleves.FirstOrDefault(e => e.Id == ligne.EleveId);
            if (eleve is null)
            {
                MessageErreurAction = "Cet élève est introuvable : son certificat de scolarité ne peut pas être établi.";
                return null;
            }

            var (classe, annee) = InscriptionDocument.Recente(eleve.Id, _inscriptions, _classesParId.Values, _anneesParId.Values);
            if (classe is null)
            {
                MessageErreurAction = $"{eleve.Prenom} {eleve.Nom} n'est inscrit(e) dans aucune classe : son certificat de scolarité ne peut pas être établi.";
                return null;
            }

            var etablissement = await _serviceEtablissement.ObtenirEtablissementAsync(CancellationToken.None);
            var document = ConstructeurDocumentCertificat.Construire(new EntreeDocumentCertificat(eleve, classe, annee, etablissement, DateTime.Today));
            return ExportDocuments.PourCertificat(format, document);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreurAction = ex.Message;
            return null;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreurAction = TraducteurErreurs.VersMessageHumain(ex);
            return null;
        }
    }

    public void SignalerAvancement(string? avancement) => AvancementExport = avancement;

    public void ConfirmerExport(string message)
    {
        MessageErreurAction = null;
        MessageConfirmation = message;
    }

    public void SignalerEchecExport(string message)
    {
        MessageConfirmation = null;
        MessageErreurAction = message;
    }

    /// <summary>Barre de sélection groupée, "Télécharger" : construit un vrai
    /// CSV des lignes cochées — mêmes principes que
    /// FinancesViewModel.ConstruireExportCsv.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var selection = Lignes.Where(l => l.EstSelectionne).ToList();
        var builder = new StringBuilder();
        builder.AppendLine("Document;Type;Eleve;Matricule;Classe;Date");
        foreach (var ligne in selection)
        {
            builder.AppendLine($"{ligne.Nom};{ligne.TypeLibelle};{ligne.NomEleve};{ligne.Matricule};{ligne.Classe};{ligne.Date}");
        }

        var nomFichier = $"documents-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    private static (string Titre, string Initiales) LibelleEtInitiales(TypeDocument type) => type switch
    {
        TypeDocument.Certificat => ("Certificat de scolarité", "CE"),
        TypeDocument.CarteScolaire => ("Carte scolaire", "CA"),
        _ => ("Document", "DO"),
    };

    private static string FormaterDate(DateTime date) => date.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR"));
}
