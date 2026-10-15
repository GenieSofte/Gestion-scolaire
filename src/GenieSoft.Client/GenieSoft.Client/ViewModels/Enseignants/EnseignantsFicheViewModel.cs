using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>Une classe assignée à l'enseignant consulté (carte "Classes et
/// matière" d'EnseignantsFicheView), résolue depuis les affectations réelles.</summary>
public sealed record ClasseAssigneeLigne(string Classe, string Matiere, bool ProfesseurPrincipal);

/// <summary>Un document réel déposé pour l'enseignant consulté (carte
/// "Documents"), résolu depuis GET /api/enseignants/{id}/documents.</summary>
public sealed record DocumentEnseignantLigne(Guid Id, string Type, string Libelle, string NomFichier, string TailleAffichee);

/// <summary>
/// Alimente EnseignantsFicheView : la fiche détail d'un enseignant.
/// L'identité affichée vient de ContexteFicheEnseignant.Prochain quand la
/// navigation arrive d'EnseignantsListeViewModel (modale d'aperçu, "Ouvrir la
/// fiche complète") ; à défaut, elle retombe sur une enseignante de
/// démonstration — même patron qu'ElevesFicheViewModel/ClassesFicheViewModel.
///
/// Retravaillée le 2026-09-20 (recommandation UX/UI validée), même chantier
/// que ClassesFicheViewModel : "Classes et matière" (affectations réelles de
/// l'enseignant, croisées avec Matieres/Classes) et "Documents" (réels,
/// GET/POST /api/enseignants/{id}/documents) chargés de façon asynchrone au
/// lieu d'être écrits en dur. "Modifier", "Emploi du temps" et
/// "Désactiver/Réactiver" sont désormais câblés (mêmes commandes
/// qu'EnseignantsListeViewModel, dupliquées ici : cette fiche est une
/// destination de navigation à part entière). "Imprimer la fiche" est retiré
/// : aucune capacité PDF/impression réelle n'existe dans ce projet (même
/// raisonnement que le bouton retiré d'EmploiDuTempsView).
///
/// Date de naissance/Adresse/Contact du panneau "Informations personnelles"
/// et "Contact" restent démonstratifs : Enseignant ne porte aucun de ces
/// champs côté backend.
/// </summary>
public sealed partial class EnseignantsFicheViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IClasseRepository _serviceClasses;
    private readonly IStatutEnseignantRepository _serviceStatutsEnseignants;
    private readonly IDocumentEnseignantRepository _serviceDocuments;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly EnseignantLigne? _enseignant;

    private System.Collections.Generic.IReadOnlyList<StatutEnseignantApiDto> _statutsDisponibles = [];

    [ObservableProperty]
    public partial string NomAffiche { get; set; }

    [ObservableProperty]
    public partial string InitialesAffichees { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatutAffiche))]
    public partial bool ActifAffiche { get; set; }

    public string StatutAffiche => ActifAffiche ? "Actif" : "Inactif";

    [ObservableProperty]
    public partial string? TelephoneAffiche { get; set; }

    [ObservableProperty]
    public partial string? QualificationAffichee { get; set; }

    [ObservableProperty]
    public partial string? SpecialiteAffichee { get; set; }

    /// <summary>Fil d'Ariane (enseignants-fiche.html:78-82).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    public ObservableCollection<ClasseAssigneeLigne> ClassesAssignees { get; } = [];

    public ObservableCollection<DocumentEnseignantLigne> Documents { get; } = [];

    [ObservableProperty]
    public partial bool EstEnCoursDepot { get; set; }

    [ObservableProperty]
    public partial string? ErreurDocument { get; set; }

    public EnseignantsFicheViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IStatutEnseignantRepository>(),
               new ServiceDocumentsEnseignant(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>())
    {
    }

    public EnseignantsFicheViewModel(
        IAffectationEnseignantRepository serviceAffectations,
        IMatiereRepository serviceMatieres,
        IClasseRepository serviceClasses,
        IStatutEnseignantRepository serviceStatutsEnseignants,
        IDocumentEnseignantRepository serviceDocuments,
        IEnseignantRepository serviceEnseignants)
    {
        _serviceAffectations = serviceAffectations;
        _serviceMatieres = serviceMatieres;
        _serviceClasses = serviceClasses;
        _serviceStatutsEnseignants = serviceStatutsEnseignants;
        _serviceDocuments = serviceDocuments;
        _serviceEnseignants = serviceEnseignants;

        _enseignant = ContexteFicheEnseignant.Prochain;
        ContexteFicheEnseignant.Prochain = null;

        NomAffiche = _enseignant?.Nom ?? "Zeinabou Moussa";
        InitialesAffichees = _enseignant?.Initiales ?? "ZM";
        ActifAffiche = _enseignant?.Actif ?? true;
        TelephoneAffiche = _enseignant?.Telephone;
        QualificationAffichee = _enseignant?.Qualification;
        SpecialiteAffichee = _enseignant?.Specialite;

        FilAriane =
        [
            new("Enseignants", false),
            new(NomAffiche, true),
        ];

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;

        if (_enseignant is null || !SessionUtilisateur.EstConnecte)
        {
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheStatuts = _serviceStatutsEnseignants.ObtenirStatutsEnseignantsAsync(ct);
            var tacheDocuments = _serviceDocuments.ObtenirDocumentsAsync(_enseignant.Id, ct);
            await Task.WhenAll(tacheAffectations, tacheMatieres, tacheClasses, tacheStatuts, tacheDocuments);

            _statutsDisponibles = tacheStatuts.Result;

            var nomsMatieres = tacheMatieres.Result.ToDictionary(m => m.Id, m => m.Nom);
            var nomsClasses = tacheClasses.Result.ToDictionary(c => c.Id, c => c.Nom);

            ClassesAssignees.Clear();
            foreach (var affectation in tacheAffectations.Result.Where(a => a.EnseignantId == _enseignant.Id))
            {
                ClassesAssignees.Add(new ClasseAssigneeLigne(
                    nomsClasses.GetValueOrDefault(affectation.ClasseId, "—"),
                    nomsMatieres.GetValueOrDefault(affectation.MatiereId, "—"),
                    affectation.ProfesseurPrincipal));
            }

            RepeuplerDocuments(tacheDocuments.Result);
        }
        catch (AppelApiEchoueException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste de la fiche (identité déjà connue via
            // ContexteFicheEnseignant) — même tolérance que ClassesFicheViewModel.
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste de la fiche (identité déjà connue via
            // ContexteFicheEnseignant) — même tolérance que ClassesFicheViewModel.
        }
        finally
        {
            EstChargement = false;
        }
    }

    private void RepeuplerDocuments(IEnumerable<DocumentEnseignantApiDto> documents)
    {
        Documents.Clear();
        foreach (var document in documents)
        {
            var libelle = document.Type switch
            {
                "diplome" => "Diplôme",
                "contrat_travail" => "Contrat de travail",
                _ => document.Type,
            };
            Documents.Add(new DocumentEnseignantLigne(document.Id, document.Type, libelle, document.NomFichier, FormaterTaille(document.TailleOctets)));
        }
    }

    private static string FormaterTaille(int octets) => octets switch
    {
        < 1024 => $"{octets} o",
        < 1024 * 1024 => $"{octets / 1024.0:0.#} Ko",
        _ => $"{octets / (1024.0 * 1024.0):0.#} Mo",
    };

    /// <summary>Taille maximale d'un document enseignant — doit rester
    /// identique à <c>[RequestSizeLimit]</c> sur
    /// <c>DocumentsEnseignantController.Deposer</c> (10 Mo), vérifiée ici
    /// pour afficher un message personnalisé avant l'envoi plutôt qu'un
    /// 413 brut traduit en "L'Api a répondu avec une erreur (413)."
    /// (ServiceApiBase.LireMessageErreurAsync n'a aucun message dédié pour
    /// ce cas, le corps d'un 413 Kestrel n'étant pas du JSON).</summary>
    private const int TailleDocumentMaxOctets = 10 * 1024 * 1024;

    /// <summary>Dépose un document (diplôme ou contrat de travail) — appelé
    /// depuis le code-behind de la vue une fois un fichier choisi via le
    /// sélecteur de fichiers du système (Avalonia StorageProvider, hors
    /// portée d'un ViewModel).</summary>
    public async Task DeposerDocumentAsync(string type, string nomFichier, string typeContenu, byte[] contenu)
    {
        if (_enseignant is null) return;

        if (contenu.Length > TailleDocumentMaxOctets)
        {
            ErreurDocument = $"Le fichier « {nomFichier} » ({FormaterTaille(contenu.Length)}) dépasse la taille maximale autorisée (10 Mo).";
            return;
        }

        EstEnCoursDepot = true;
        ErreurDocument = null;
        try
        {
            await _serviceDocuments.DeposerDocumentAsync(_enseignant.Id, type, nomFichier, typeContenu, contenu, CancellationToken.None);
            var documents = await _serviceDocuments.ObtenirDocumentsAsync(_enseignant.Id, CancellationToken.None);
            RepeuplerDocuments(documents);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurDocument = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurDocument = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursDepot = false;
        }
    }

    /// <summary>Télécharge le contenu binaire d'un document — appelé depuis
    /// le code-behind de la vue, qui propose ensuite l'enregistrement via le
    /// sélecteur de fichiers du système.</summary>
    public async Task<(string NomFichier, string TypeContenu, byte[] Contenu)?> TelechargerDocumentAsync(DocumentEnseignantLigne document)
    {
        if (_enseignant is null) return null;

        try
        {
            return await _serviceDocuments.TelechargerDocumentAsync(_enseignant.Id, document.Id, CancellationToken.None);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurDocument = ex.Message;
            return null;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurDocument = TraducteurErreurs.VersMessageHumain(ex);
            return null;
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>"Emploi du temps" (menu "…" et carte latérale).</summary>
    [RelayCommand]
    private void VoirEmploiDuTemps()
    {
        if (_enseignant is null) return;
        ContexteEmploiDuTempsEnseignant.Prochain = (_enseignant.Id, _enseignant.Nom);
        NavigationDemandee?.Invoke(this, "enseignants-emploi-du-temps");
    }

    /// <summary>"Voir son tableau de bord" (carte latérale) : navigue vers le
    /// tableau de bord de cet enseignant.</summary>
    [RelayCommand]
    private void VoirTableauDeBord()
    {
        if (_enseignant is null) return;
        ContexteTableauDeBordEnseignant.Prochain = _enseignant;
        NavigationDemandee?.Invoke(this, "enseignants-tableau-de-bord");
    }

    /// <summary>"Modifier" (bouton d'en-tête) : même modale
    /// qu'EnseignantsListeViewModel.ModifierEnseignantCommand. Depuis cette
    /// revue, les champs affichés sont réappliqués après un enregistrement
    /// réussi (même patron que BasculerActifAsync) — avant ça, la fiche
    /// restait figée sur l'identité d'origine malgré une modification
    /// réussie.</summary>
    [RelayCommand]
    private async Task ModifierAsync()
    {
        if (_enseignant is null) return;
        var vm = new ModifierEnseignantViewModel(
            _enseignant, _statutsDisponibles, _serviceEnseignants,
            ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>());
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);

        if (enregistre == true)
        {
            NomAffiche = $"{vm.Prenom} {vm.Nom}";
            InitialesAffichees = CalculerInitiales(vm.Prenom, vm.Nom);
            TelephoneAffiche = string.IsNullOrWhiteSpace(vm.Telephone) ? null : vm.Telephone.Trim();
            QualificationAffichee = string.IsNullOrWhiteSpace(vm.Qualification) ? null : vm.Qualification.Trim();
            SpecialiteAffichee = string.IsNullOrWhiteSpace(vm.Specialite) ? null : vm.Specialite.Trim();
        }
    }

    /// <summary>Même calcul que EnseignantLigne.CalculerInitiales (privé sur
    /// cette classe-là) — dupliqué ici plutôt qu'exposé publiquement pour ne
    /// pas élargir la surface d'EnseignantLigne pour un seul appelant.</summary>
    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    /// <summary>"Désactiver l'enseignant" / "Réactiver" (menu "…") : même
    /// commande qu'EnseignantsListeViewModel.BasculerActifCommand.</summary>
    [RelayCommand]
    private async Task BasculerActifAsync()
    {
        if (_enseignant is null) return;
        var nouvelActif = !ActifAffiche;
        var titre = nouvelActif ? "Réactiver cet enseignant ?" : "Désactiver cet enseignant ?";
        var message = nouvelActif
            ? $"{NomAffiche} redeviendra actif et apparaîtra de nouveau parmi les enseignants actifs."
            : $"{NomAffiche} sera marqué comme inactif. Il restera consultable et pourra être réactivé plus tard.";

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            titre, message,
            ct => _serviceEnseignants.ChangerStatutActifEnseignantAsync(_enseignant.Id, nouvelActif, ct),
            texteConfirmer: nouvelActif ? "Réactiver" : "Désactiver",
            destructif: !nouvelActif);

        if (confirme)
        {
            ActifAffiche = nouvelActif;
        }
    }
}
