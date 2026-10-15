using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>Un tuteur réel de l'élève consulté (carte "Tuteurs et
/// contacts"), résolu en croisant GET /api/eleves-tuteurs et GET
/// /api/tuteurs.</summary>
public sealed record TuteurEleveLigne(
    string Nom, string Initiales, string? LienParente, bool ContactUrgence, string TelephonePrincipal, string? TelephoneSecondaire);

/// <summary>Un document réel de l'élève consulté (cartes "Documents"),
/// résolu en croisant GET /api/documents-eleve et GET /api/types-document.
/// Pas de bouton "Télécharger" associé : DocumentsEleveController ne porte
/// que des métadonnées (Fourni oui/non + un chemin texte), aucun contenu
/// binaire réel à servir — contrairement aux documents enseignant.</summary>
public sealed record DocumentEleveLigne(Guid Id, string Type, bool Fourni)
{
    public string FourniLibelle => Fourni ? "Fourni" : "Non fourni";
}

/// <summary>
/// Alimente ElevesFicheView : la fiche détail d'un élève (eleves-fiche.html,
/// 482 lignes). L'identité affichée vient de ContexteFicheEleve.Prochain
/// quand la navigation arrive d'ElevesListeViewModel ; à défaut, elle
/// retombe sur une élève de démonstration.
///
/// Retravaillée le 2026-09-21 (refonte Élèves validée), même chantier que
/// EnseignantsFicheViewModel/ClassesFicheViewModel : "Tuteurs et contacts"
/// (relations réelles élève-tuteur) et "Documents" (réels, métadonnées
/// seulement) chargés de façon asynchrone au lieu d'être écrits en dur.
/// "Modifier" (modale, PAS l'écran "Nouvel élève" en plein écran — demandé
/// explicitement ainsi), "Générer la carte scolaire/le certificat", "Voir
/// l'emploi du temps" (résolu via la classe de l'inscription active de
/// l'élève) et "Désactiver/Réactiver" sont désormais câblés. "Imprimer le
/// relevé" et les "Aperçu — portail parent/élève" sont retirés : aucune
/// capacité PDF/impression réelle n'existe dans ce projet (même
/// raisonnement que le bouton retiré de BulletinView/RecuView), et aucun
/// portail self-service parent/élève n'existe côté Avalonia (chantier
/// séparé, hors périmètre).
///
/// Adresse/Régime du panneau "Informations personnelles" et "Historique de
/// scolarité" restent démonstratifs : Eleve ne porte aucun de ces champs
/// côté backend. "Situation financière" câblée sur les échéanciers réels
/// depuis le 2026-09-30 (voir AppliquerSituationFinanciere) — corrige un
/// bug signalé par l'utilisateur (mêmes chiffres pour tous les élèves).
/// L'onglet Finances (échéancier + "Voir le reçu") câblé le même jour, même
/// raison (voir ConstruireVersements) — le lien "Voir le reçu" restait
/// affiché même sans aucun paiement réel. L'onglet Notes reste hors
/// périmètre de ce chantier.
/// </summary>
public sealed partial class ElevesFicheViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IEleveRepository _serviceEleves;
    private readonly IStatutEleveRepository _serviceStatutsEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository _serviceClasses;
    private readonly ITuteurRepository _serviceTuteurs;
    private readonly IEleveTuteurRepository _serviceElevesTuteurs;
    private readonly IDocumentEleveRepository _serviceDocuments;
    private readonly ITypeDocumentRepository _serviceTypesDocument;
    private readonly IEcheancierRepository _serviceEcheanciers;
    private readonly IPaiementRepository _servicePaiements;
    private readonly EleveLigne? _eleve;

    /// <summary>Classe résolue via l'inscription la plus récente de l'élève
    /// — alimente <see cref="ClasseAffichee"/> et <see cref="VoirEmploiDuTempsCommand"/>.</summary>
    private Guid? _classeId;

    [ObservableProperty]
    public partial string NomAffiche { get; set; }

    [ObservableProperty]
    public partial string InitialesAffichees { get; set; }

    public string MatriculeAffiche { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatutAffiche))]
    public partial bool ActifAffiche { get; set; }

    public string StatutAffiche => ActifAffiche ? "Actif" : "Inactif";

    [ObservableProperty]
    public partial string DateNaissanceAffichee { get; set; }

    [ObservableProperty]
    public partial string SexeAffiche { get; set; }

    /// <summary>Fil d'Ariane (eleves-fiche.html:78-82).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    /// <summary>Nom de la classe de l'inscription la plus récente de
    /// l'élève, résolu au chargement — "—" tant qu'aucune inscription n'est
    /// trouvée (élève jamais inscrit, ou chargement en cours).</summary>
    [ObservableProperty]
    public partial string ClasseAffichee { get; set; } = "—";

    public ObservableCollection<TuteurEleveLigne> Tuteurs { get; } = [];

    public ObservableCollection<DocumentEleveLigne> Documents { get; } = [];

    // ---------- Situation financière (carte "fiche-side") ----------
    //
    // Corrige un vrai bug signalé par l'utilisateur (2026-09-30) : cette
    // carte restait 100% démonstrative (mêmes chiffres pour tous les
    // élèves), alors que GET /api/echeanciers (déjà utilisé par
    // FinancesViewModel) porte les vraies données par élève. Statut
    // calculé EN DIRECT avec les MÊMES seuils que PaiementLigne.Statut
    // (ViewModels/Finances/PaiementLigne.cs) — à garder synchronisé si
    // cette définition change là-bas : À jour tant que rien n'est dû ou
    // que l'échéance n'est pas dépassée, En retard si un paiement partiel
    // existe malgré une échéance dépassée, Impayé sinon.

    [ObservableProperty]
    public partial bool AucuneSituationFinanciere { get; set; } = true;

    [ObservableProperty]
    public partial string MontantDuAnnuelAffiche { get; set; } = "0";

    /// <summary>Montant réglé, formaté — alimente le grand chiffre de
    /// l'en-tête de l'onglet Finances (ElevesFicheView.axaml), qui montre
    /// le "payé" en avant plutôt que le "dû" comme la carte de la vue
    /// d'ensemble.</summary>
    [ObservableProperty]
    public partial string MontantPayeAnnuelAffiche { get; set; } = "0";

    [ObservableProperty]
    public partial double PourcentagePaye { get; set; }

    [ObservableProperty]
    public partial string TexteResumePaiement { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatutFinancierLibelle { get; set; } = "À jour";

    [ObservableProperty]
    public partial bool EstFinancesAJour { get; set; } = true;

    [ObservableProperty]
    public partial bool EstFinancesEnRetard { get; set; }

    [ObservableProperty]
    public partial bool EstFinancesImpaye { get; set; }

    [ObservableProperty]
    public partial string MontantProchaineEcheanceAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteProchaineEcheanceSuffixe { get; set; } = string.Empty;

    public ElevesFicheViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IStatutEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<ITuteurRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEleveTuteurRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IDocumentEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<ITypeDocumentRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEcheancierRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IPaiementRepository>())
    {
    }

    public ElevesFicheViewModel(
        IEleveRepository serviceEleves,
        IStatutEleveRepository serviceStatutsEleves,
        IInscriptionRepository serviceInscriptions,
        IClasseRepository serviceClasses,
        ITuteurRepository serviceTuteurs,
        IEleveTuteurRepository serviceElevesTuteurs,
        IDocumentEleveRepository serviceDocuments,
        ITypeDocumentRepository serviceTypesDocument,
        IEcheancierRepository serviceEcheanciers,
        IPaiementRepository servicePaiements)
    {
        _serviceEleves = serviceEleves;
        _serviceStatutsEleves = serviceStatutsEleves;
        _serviceInscriptions = serviceInscriptions;
        _serviceClasses = serviceClasses;
        _serviceTuteurs = serviceTuteurs;
        _serviceElevesTuteurs = serviceElevesTuteurs;
        _serviceDocuments = serviceDocuments;
        _serviceTypesDocument = serviceTypesDocument;
        _serviceEcheanciers = serviceEcheanciers;
        _servicePaiements = servicePaiements;

        _eleve = ContexteFicheEleve.Prochain;
        ContexteFicheEleve.Prochain = null;

        NomAffiche = _eleve?.Nom ?? "Aminata Souleymane";
        InitialesAffichees = _eleve?.Initiales ?? "AS";
        MatriculeAffiche = _eleve?.Matricule ?? "NE-LSA-2026-0107";
        ActifAffiche = _eleve?.Actif ?? true;
        DateNaissanceAffichee = _eleve is { DateNaissance.Ticks: > 0 } ? _eleve.DateNaissance.ToString("dd/MM/yyyy") : "—";
        SexeAffiche = string.IsNullOrWhiteSpace(_eleve?.Sexe) ? "—" : _eleve.Sexe;

        FilAriane =
        [
            new("Élèves", false),
            new(NomAffiche, true),
        ];

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;

        if (_eleve is null || !SessionUtilisateur.EstConnecte)
        {
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheTuteursLiens = _serviceElevesTuteurs.ObtenirElevesTuteursAsync(ct);
            var tacheTuteurs = _serviceTuteurs.ObtenirTuteursAsync(ct);
            var tacheDocuments = _serviceDocuments.ObtenirDocumentsEleveAsync(ct);
            var tacheTypesDocument = _serviceTypesDocument.ObtenirTypesDocumentAsync(ct);
            var tacheEcheanciers = _serviceEcheanciers.ObtenirEcheanciersAsync(ct);
            var tachePaiements = _servicePaiements.ObtenirPaiementsAsync(ct);
            await Task.WhenAll(tacheInscriptions, tacheClasses, tacheTuteursLiens, tacheTuteurs, tacheDocuments, tacheTypesDocument, tacheEcheanciers, tachePaiements);

            var echeanciersEleve = tacheEcheanciers.Result.Where(e => e.EleveId == _eleve.Id).ToList();
            AppliquerSituationFinanciere(echeanciersEleve);
            ConstruireVersements(echeanciersEleve, tachePaiements.Result.Where(p => p.EleveId == _eleve.Id).ToList());

            // Classe résolue via la DERNIÈRE inscription trouvée pour cet
            // élève (l'Api ne distingue pas explicitement une inscription
            // "active" — même limite assumée qu'ElevesListeViewModel pour
            // son filtre par classe).
            var inscription = tacheInscriptions.Result.LastOrDefault(i => i.EleveId == _eleve.Id);
            if (inscription is not null)
            {
                _classeId = inscription.ClasseId;
                ClasseAffichee = tacheClasses.Result.FirstOrDefault(c => c.Id == inscription.ClasseId)?.Nom ?? "—";
            }

            var tuteursParId = tacheTuteurs.Result.ToDictionary(t => t.Id);
            Tuteurs.Clear();
            foreach (var lien in tacheTuteursLiens.Result.Where(l => l.EleveId == _eleve.Id))
            {
                if (!tuteursParId.TryGetValue(lien.TuteurId, out var tuteur)) continue;
                Tuteurs.Add(new TuteurEleveLigne(
                    $"{tuteur.Prenom} {tuteur.Nom}", CalculerInitiales(tuteur.Prenom, tuteur.Nom),
                    tuteur.LienParente, lien.ContactUrgence, tuteur.TelephonePrincipal, tuteur.TelephoneSecondaire));
            }

            var nomsTypesDocument = tacheTypesDocument.Result.ToDictionary(t => t.Id, t => t.Nom);
            Documents.Clear();
            foreach (var document in tacheDocuments.Result.Where(d => d.EleveId == _eleve.Id))
            {
                Documents.Add(new DocumentEleveLigne(document.Id, nomsTypesDocument.GetValueOrDefault(document.TypeDocumentId, "—"), document.Fourni));
            }
        }
        catch (AppelApiEchoueException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste de la fiche (identité déjà connue via
            // ContexteFicheEleve) — même tolérance qu'EnseignantsFicheViewModel.
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste de la fiche (identité déjà connue via
            // ContexteFicheEleve) — même tolérance qu'EnseignantsFicheViewModel.
        }
        finally
        {
            EstChargement = false;
        }
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    /// <summary>Remplit les propriétés de la carte "Situation financière" à
    /// partir des échéanciers réels de CET élève (déjà filtrés par
    /// EleveId par l'appelant). Voir le commentaire de tête de la section
    /// "Situation financière" pour la définition du statut.</summary>
    private void AppliquerSituationFinanciere(IReadOnlyList<EcheancierApiDto> echeanciersEleve)
    {
        AucuneSituationFinanciere = echeanciersEleve.Count == 0;
        if (AucuneSituationFinanciere) return;

        var totalDu = echeanciersEleve.Sum(e => e.MontantTotal - e.MontantReduction);
        var totalPaye = echeanciersEleve.Sum(e => e.MontantPaye);
        var solde = Math.Max(0m, totalDu - totalPaye);
        var nombreSoldes = echeanciersEleve.Count(e => e.Solde <= 0);
        var echeanceProchaine = echeanciersEleve
            .Where(e => e.Solde > 0 && e.Echeance.HasValue)
            .OrderBy(e => e.Echeance)
            .FirstOrDefault();

        MontantDuAnnuelAffiche = FormaterFcfa(totalDu);
        MontantPayeAnnuelAffiche = FormaterFcfa(totalPaye);
        PourcentagePaye = totalDu > 0 ? (double)Math.Clamp(totalPaye / totalDu * 100m, 0m, 100m) : 0d;
        TexteResumePaiement =
            $"{FormaterFcfa(totalPaye)} FCFA réglés sur {FormaterFcfa(totalDu)} FCFA · " +
            $"{nombreSoldes} versement{(nombreSoldes > 1 ? "s" : string.Empty)} sur {echeanciersEleve.Count}";

        var echeanceDepassee = solde > 0 && echeanceProchaine?.Echeance is { } date && date.Date < DateTime.Today;
        StatutFinancierLibelle = (solde <= 0 || !echeanceDepassee) ? "À jour" : totalPaye > 0 ? "En retard" : "Impayé";
        EstFinancesAJour = StatutFinancierLibelle == "À jour";
        EstFinancesEnRetard = StatutFinancierLibelle == "En retard";
        EstFinancesImpaye = StatutFinancierLibelle == "Impayé";

        if (echeanceProchaine is not null)
        {
            MontantProchaineEcheanceAffiche = $"{FormaterFcfa(echeanceProchaine.Solde)} FCFA";
            TexteProchaineEcheanceSuffixe = echeanceProchaine.Echeance is { } d
                ? $" — {d.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))}"
                : string.Empty;
        }
        else
        {
            MontantProchaineEcheanceAffiche = string.Empty;
            TexteProchaineEcheanceSuffixe = "Aucune échéance en attente.";
        }
    }

    /// <summary>Espace normal (U+0020) comme séparateur de milliers, même
    /// convention que PaiementLigne.FormaterFcfa (ViewModels/Finances).</summary>
    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Bouton retour (eleves-fiche.html:85) : cible réellement la
    /// liste des élèves.</summary>
    [RelayCommand]
    private void Retour() => NavigationDemandee?.Invoke(this, "eleves");

    /// <summary>"Modifier" (bouton d'en-tête) : ouvre la modale "Modifier un
    /// élève" (voir ModifierEleveViewModel) — PAS une réutilisation
    /// d'ElevesNouveauView en plein écran, contrairement au prototype.
    /// Depuis cette revue, les champs affichés sont réappliqués après un
    /// enregistrement réussi (même patron que BasculerActifAsync) — avant
    /// ça, la fiche restait figée sur l'identité d'origine malgré une
    /// modification réussie (limite assumée par la revue du 2026-10-02,
    /// RAPPORT.md §39.16, qui portait uniquement sur la rigueur de la
    /// modale elle-même).</summary>
    [RelayCommand]
    private async Task ModifierAsync()
    {
        if (_eleve is null) return;
        var vm = new ModifierEleveViewModel(_eleve, _serviceEleves, ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>());
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);

        if (enregistre == true)
        {
            NomAffiche = $"{vm.Prenom} {vm.Nom}";
            InitialesAffichees = CalculerInitiales(vm.Prenom, vm.Nom);
            DateNaissanceAffichee = vm.DateNaissance is { } date ? date.Date.ToString("dd/MM/yyyy") : "—";
            var sexe = vm.SexeIndex switch { 0 => "Féminin", 1 => "Masculin", _ => null };
            SexeAffiche = string.IsNullOrWhiteSpace(sexe) ? "—" : sexe;
        }
    }

    /// <summary>"Générer la carte scolaire" (menu "…") : navigue vers la
    /// carte scolaire réelle de cet élève (voir CarteScolaireViewModel).</summary>
    [RelayCommand]
    private void VoirCarteScolaire()
    {
        if (_eleve is null) return;
        ContexteDocumentEleve.Prochain = _eleve;
        NavigationDemandee?.Invoke(this, "eleves-carte-scolaire");
    }

    /// <summary>"Générer le certificat de scolarité" (menu "…") : navigue
    /// vers le certificat réel de cet élève (voir CertificatViewModel).</summary>
    [RelayCommand]
    private void VoirCertificat()
    {
        if (_eleve is null) return;
        ContexteDocumentEleve.Prochain = _eleve;
        NavigationDemandee?.Invoke(this, "eleves-certificat");
    }

    /// <summary>"Voir l'emploi du temps" (menu "…") : absent du prototype
    /// (aucun onglet ni bouton dédié dans eleves-fiche.html) mais demandé
    /// explicitement — réutilise l'écran "Emploi du temps (classe)" déjà
    /// réel, filtré sur la classe de l'inscription la plus récente de
    /// l'élève (voir <see cref="_classeId"/>), un élève n'ayant pas d'emploi
    /// du temps qui lui soit propre : le sien EST celui de sa classe.</summary>
    [RelayCommand(CanExecute = nameof(PeutVoirEmploiDuTemps))]
    private void VoirEmploiDuTemps()
    {
        if (_classeId is not { } classeId) return;
        ContexteEmploiDuTempsClasse.Prochain = (classeId, ClasseAffichee);
        NavigationDemandee?.Invoke(this, "classes-emploi-du-temps");
    }

    private bool PeutVoirEmploiDuTemps() => _classeId is not null;

    partial void OnClasseAfficheeChanged(string value) => VoirEmploiDuTempsCommand.NotifyCanExecuteChanged();

    /// <summary>"Voir le portail élève" (menu "…") : aperçu ADMIN réel du
    /// portail élève de cet élève — pas un self-service élève (hors
    /// périmètre, voir le commentaire de tête de PortailEleveViewModel).</summary>
    [RelayCommand]
    private void VoirPortailEleve()
    {
        if (_eleve is null) return;
        ContextePortailEleve.Prochain = _eleve;
        NavigationDemandee?.Invoke(this, "eleves-portail-eleve");
    }

    /// <summary>"Voir le portail parent" (menu "…") : aperçu ADMIN réel du
    /// portail parent de cet élève.</summary>
    [RelayCommand]
    private void VoirPortailParent()
    {
        if (_eleve is null) return;
        ContextePortailEleve.Prochain = _eleve;
        NavigationDemandee?.Invoke(this, "eleves-portail-parent");
    }

    /// <summary>"Ajouter" (carte "Tuteurs et contacts") : ouvre la modale
    /// "Ajouter un tuteur" (voir AjouterTuteurViewModel), qui crée
    /// réellement un tuteur (POST /api/tuteurs) et l'associe à cet élève
    /// (POST /api/eleves-tuteurs), puis recharge la liste si enregistrée.</summary>
    [RelayCommand]
    private async Task AjouterTuteurAsync()
    {
        if (_eleve is null) return;
        var vm = new AjouterTuteurViewModel(_eleve.Id, _serviceTuteurs, _serviceElevesTuteurs);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerAsync();
        }
    }

    /// <summary>"Désactiver l'élève" / "Réactiver" (menu "…", rebaptisé
    /// depuis "Désinscrire l'élève" du prototype pour refléter la vraie
    /// action derrière : même changement de statut qu'ElevesListeViewModel.
    /// ArchiverAsync/ReactiverAsync, dupliqué ici — cette fiche est une
    /// destination de navigation à part entière, même patron
    /// qu'EnseignantsFicheViewModel.BasculerActifAsync.</summary>
    [RelayCommand]
    private async Task BasculerActifAsync()
    {
        if (_eleve is null) return;
        var nouvelActif = !ActifAffiche;
        var titre = nouvelActif ? "Réactiver cet élève ?" : "Désactiver cet élève ?";
        var message = nouvelActif
            ? $"{NomAffiche} redeviendra actif et apparaîtra de nouveau parmi les élèves actifs."
            : $"{NomAffiche} sera marqué comme inactif. Il restera consultable et pourra être réactivé plus tard.";

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            titre, message,
            async ct =>
            {
                // Corrigé le 2026-10-02 (même bug qu'ElevesListeViewModel.
                // ArchiverAsync/ReactiverAsync) : "INACTIF"/"ACTIF" ne sont
                // que des codes PRÉFÉRÉS, pas les seuls valides — tout statut
                // dont CompteCommeActif correspond fait l'affaire.
                var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(ct);
                var code = nouvelActif ? "ACTIF" : "INACTIF";
                var statut = statuts.FirstOrDefault(s => s.Code == code)
                    ?? statuts.FirstOrDefault(s => s.CompteCommeActif == nouvelActif);
                if (statut is null)
                {
                    throw new AppelApiEchoueException(
                        $"Aucun statut {(nouvelActif ? "actif" : "inactif")} n'est configuré pour cet établissement.");
                }

                await _serviceEleves.ChangerStatutAsync(_eleve.Id, statut.Id, ct);
            },
            texteConfirmer: nouvelActif ? "Réactiver" : "Désactiver",
            destructif: !nouvelActif);

        if (confirme)
        {
            ActifAffiche = nouvelActif;
        }
    }

    /// <summary>Les 9 lignes de démonstration du relevé de notes
    /// (eleves-fiche.html:232-240), dans le même ordre. Aucune donnée
    /// inventée — hors périmètre du chantier "Documents/Tuteurs/Actions"
    /// (onglet Notes).</summary>
    public IReadOnlyList<NoteLigne> Notes { get; } =
    [
        new("Mathématiques", "4", "14", "Bon trimestre"),
        new("Français", "4", "13", "Ensemble satisfaisant"),
        new("Sciences (SVT)", "2", "15", "Très bon niveau"),
        new("Physique-Chimie", "3", "12", "Peut mieux faire"),
        new("Histoire-Géographie", "2", "11", "Manque de régularité"),
        new("Informatique", "1", "16", "Excellent travail"),
        new("Anglais", "2", "14", "Bonne participation"),
        new("Éducation physique et sportive", "1", "15", "Très bon esprit"),
        new("Éducation islamique", "1", "17", "Excellents résultats"),
    ];

    /// <summary>L'échéancier de l'onglet Finances (eleves-fiche.html:
    /// 292-306), une ligne par échéancier réel de l'élève — corrige un bug
    /// signalé par l'utilisateur (2026-09-30) : "Voir le reçu" restait
    /// affiché même sans aucun paiement réel, les 3 lignes étant une pure
    /// démonstration codée en dur. Voir ConstruireVersements.</summary>
    public ObservableCollection<VersementLigne> Versements { get; } = [];

    /// <summary>Reconstruit <see cref="Versements"/> à partir des
    /// échéanciers et paiements réels de CET élève (déjà filtrés par
    /// EleveId par l'appelant), triés par échéance croissante (nulls en
    /// dernier). Un échéancier soldé (Solde &lt;= 0) affiche la date du
    /// DERNIER paiement qui lui est associé ("Réglé le ...") et, si ce
    /// paiement porte un reçu, le lien "Voir le reçu" (RecuId non nul) —
    /// même source que PaiementLigne.DernierRecuId/FinancesViewModel.
    /// VoirRecuCommand. Un échéancier non soldé (partiellement payé ou pas
    /// du tout) affiche le badge "À venir" avec son échéance.</summary>
    private void ConstruireVersements(IReadOnlyList<EcheancierApiDto> echeanciersEleve, IReadOnlyList<PaiementApiDto> paiementsEleve)
    {
        Versements.Clear();

        var echeanciersTries = echeanciersEleve
            .OrderBy(e => e.Echeance.HasValue ? 0 : 1)
            .ThenBy(e => e.Echeance)
            .ToList();

        for (var i = 0; i < echeanciersTries.Count; i++)
        {
            var echeancier = echeanciersTries[i];
            var libelle = $"Versement {i + 1} sur {echeanciersTries.Count}";
            var montant = echeancier.MontantReduction > 0
                ? $"{FormaterFcfa(echeancier.MontantTotal - echeancier.MontantReduction)} FCFA (réduction de {FormaterFcfa(echeancier.MontantReduction)} FCFA appliquée)"
                : $"{FormaterFcfa(echeancier.MontantTotal)} FCFA";

            if (echeancier.Solde <= 0)
            {
                var dernierPaiement = paiementsEleve
                    .Where(p => p.EcheancierId == echeancier.Id)
                    .OrderByDescending(p => p.DatePaiement)
                    .FirstOrDefault();
                var texteStatut = dernierPaiement is not null
                    ? $"Réglé le {dernierPaiement.DatePaiement.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))}"
                    : "Réglé";
                Versements.Add(new VersementLigne(libelle, montant, texteStatut, AVenir: false, Echeance: null, dernierPaiement?.RecuId));
            }
            else
            {
                var texteEcheance = echeancier.Echeance is { } date
                    ? $"échéance {date.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))}"
                    : "échéance non définie";
                Versements.Add(new VersementLigne(libelle, montant, string.Empty, AVenir: true, texteEcheance, RecuId: null));
            }
        }
    }

    /// <summary>"Voir le reçu" d'une ligne de l'onglet Finances : navigue
    /// vers le document Reçu du paiement associé — même patron que
    /// FinancesViewModel.VoirRecuCommand.</summary>
    [RelayCommand]
    private void VoirRecu(VersementLigne ligne)
    {
        if (ligne.RecuId is not { } recuId) return;
        ContexteRecu.Prochain = recuId;
        NavigationDemandee?.Invoke(this, "recu");
    }
}
