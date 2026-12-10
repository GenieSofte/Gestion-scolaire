using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Matieres;

/// <summary>Point 10.1 de l'audit (2026-10-19) — même patron que FiltreStatutClasse.</summary>
public enum FiltreStatutMatiere { Tous, Actives, Archivees }

/// <summary>
/// Alimente MatieresListeView avec les matières réelles de l'établissement du
/// poste (GET /api/matieres). Retravaillée le 2026-09-20 (recommandation
/// UX/UI validée, même chantier qu'Enseignants) :
///
/// - Recherche (Nom/Code) réellement câblée — contrairement à Enseignants/
///   Élèves, où elle reste décorative faute d'endpoint dédié : ici le filtre
///   est purement client sur des données déjà chargées, aucun endpoint
///   n'est nécessaire.
/// - Tri réel sur la colonne "Matière" (bascule ascendant/descendant).
/// - Le chip "Cycle : Collège" et le bouton "Filtrer" de la maquette sont
///   retirés : les colonnes Cycle/Coefficient ne sont plus des valeurs
///   figées à filtrer, mais des résumés calculés (voir MatiereLigne) —
///   un filtre statique sur une valeur qui n'existe plus telle quelle
///   n'aurait aucun sens.
/// - Clic sur une ligne -> modale d'aperçu autonome (MatiereApercuViewModel),
///   même patron que EnseignantsListeViewModel/ClassesListeViewModel.
/// - Menu "…" de chaque ligne : "Voir la fiche" (navigation réelle),
///   "Modifier" (modale réelle, PUT /api/matieres/{id}), "Archiver" (réel,
///   DELETE /api/matieres/{id}, avec confirmation) — remplace "Voir les
///   enseignants" de la maquette, qui ne cible aucun écran séparé (cette
///   information vit déjà dans la fiche, carte "Enseignants assignés").
///
/// Revue d'équipe du 2026-10-05 (RAPPORT.md §53) qui rend réels 3 éléments
/// jusqu'ici absents de cet écran (présents partout ailleurs — Élèves/
/// Enseignants/Classes/Stages) :
/// - Pagination (<see cref="PageActuelle"/>/<see cref="NombreDePages"/>) :
///   20 lignes/page, même patron qu'EnseignantsListeViewModel/
///   StagesListeViewModel.
/// - Sélection + "Exporter" (barre de sélection groupée) : CSV réel des
///   lignes cochées (voir <see cref="ConstruireExportCsv"/>) — jusqu'ici le
///   seul bouton "Exporter" de l'app resté délibérément inerte.
/// - Message de succès après "Modifier"/"Archiver" (<see cref="MessageConfirmation"/>) :
///   la liste se rechargeait jusqu'alors silencieusement.
/// </summary>
public partial class MatieresListeViewModel : ViewModelBase, IDemandeNavigation
{
    // Actions affichées selon les droits (2026-10-30), mêmes droits que les services locaux.
    public bool PeutCreer { get; } = GardeDroits.Autorise(CodesPermission.MatiereCreer);
    public bool PeutModifier { get; } = GardeDroits.Autorise(CodesPermission.MatiereModifier);
    public bool PeutArchiver { get; } = GardeDroits.Autorise(CodesPermission.MatiereArchiver);

    private readonly IMatiereRepository _serviceMatieres;
    private readonly ICoefficientMatiereRepository _serviceCoefficients;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;
    private readonly IAffectationEnseignantRepository _serviceAffectations;

    public ObservableCollection<MatiereLigne> Lignes { get; } = [];

    /// <summary>Sous-ensemble filtré (recherche) et trié de <see cref="Lignes"/>
    /// — c'est cette collection que l'ItemsSource de la ListBox lie.</summary>
    public ObservableCollection<MatiereLigne> LignesAffichees { get; } = [];

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    partial void OnTermeRechercheChanged(string value)
    {
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    /// <summary>Tri sur la colonne "Matière" (matieres.html:108, th-sort) :
    /// vrai = ordre alphabétique croissant (état par défaut de la maquette,
    /// chevron-up), faux = décroissant.</summary>
    [ObservableProperty]
    public partial bool TriAscendant { get; set; } = true;

    [RelayCommand]
    private void BasculerTri()
    {
        TriAscendant = !TriAscendant;
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    /// <summary>Point 10.1 de l'audit (2026-10-19) — même patron que ClassesListeViewModel.FiltreStatut.</summary>
    [ObservableProperty]
    public partial FiltreStatutMatiere FiltreStatut { get; set; } = FiltreStatutMatiere.Tous;

    partial void OnFiltreStatutChanged(FiltreStatutMatiere value)
    {
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    /// <summary>Taille de page de <see cref="LignesAffichees"/> (2026-10-05,
    /// §53) : la liste complète est déjà chargée en mémoire (offline-first),
    /// paginer n'est qu'une découpe locale — même constante qu'
    /// EnseignantsListeViewModel/StagesListeViewModel.</summary>
    private const int TaillePage = 20;

    /// <summary>Page courante de <see cref="LignesAffichees"/> (1-based).
    /// Recalculée/bornée par <see cref="AppliquerFiltreEtTri"/> à chaque
    /// changement de recherche/tri pour ne jamais pointer au-delà du nouveau
    /// total.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PagePrecedenteCommand))]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteCommand))]
    public partial int PageActuelle { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteCommand))]
    public partial int NombreDePages { get; set; } = 1;

    [ObservableProperty]
    public partial string TexteAffichage { get; set; } = string.Empty;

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

    private void AppliquerFiltreEtTri()
    {
        IEnumerable<MatiereLigne> parStatut = FiltreStatut switch
        {
            FiltreStatutMatiere.Actives => Lignes.Where(l => l.EstActive),
            FiltreStatutMatiere.Archivees => Lignes.Where(l => l.EstArchivee),
            _ => Lignes,
        };

        IEnumerable<MatiereLigne> visibles = string.IsNullOrWhiteSpace(TermeRecherche)
            ? parStatut
            : parStatut.Where(l =>
                l.Nom.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase) ||
                (l.Code?.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase) ?? false));

        visibles = TriAscendant
            ? visibles.OrderBy(l => l.Nom, StringComparer.OrdinalIgnoreCase)
            : visibles.OrderByDescending(l => l.Nom, StringComparer.OrdinalIgnoreCase);

        var visiblesListe = visibles.ToList();
        var total = visiblesListe.Count;
        NombreDePages = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        if (PageActuelle > NombreDePages) PageActuelle = NombreDePages;
        if (PageActuelle < 1) PageActuelle = 1;

        LignesAffichees.Clear();
        foreach (var ligne in visiblesListe.Skip((PageActuelle - 1) * TaillePage).Take(TaillePage))
            LignesAffichees.Add(ligne);

        TexteAffichage = total == 0
            ? "Aucune matière"
            : $"Affichage de {(PageActuelle - 1) * TaillePage + 1} à {Math.Min(PageActuelle * TaillePage, total)} sur {total} matière(s)";
    }

    /// <summary>"Exporter" (barre de sélection groupée, 2026-10-05, §53) :
    /// CSV réel des lignes cochées — même séparation ViewModel/code-behind
    /// et même durcissement (champs échappés) qu'EnseignantsListeViewModel/
    /// StagesListeViewModel. Jusqu'ici le seul bouton "Exporter" de l'app
    /// resté délibérément inerte.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var selection = Lignes.Where(l => l.EstSelectionne).ToList();
        var builder = new StringBuilder();
        builder.AppendLine("Nom;Code;Cycles;Coefficient;Enseignants;Classes");
        foreach (var ligne in selection)
        {
            builder.AppendLine(string.Join(';',
                ChamperCsv(ligne.Nom),
                ChamperCsv(ligne.Code ?? string.Empty),
                ChamperCsv(ligne.CyclesAffiche),
                ChamperCsv(ligne.CoefficientAffiche),
                ligne.NombreEnseignants,
                ligne.NombreClasses));
        }

        var nomFichier = $"matieres-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    private static string ChamperCsv(string valeur) => Utilitaires.ChampCsv.Ecrire(valeur);

    /// <summary>Ligne sélectionnée dans la ListBox : sélectionner une ligne
    /// ouvre la modale d'aperçu autonome, remise à null une fois refermée
    /// pour qu'une resélection de la même ligne rouvre bien la modale.</summary>
    [ObservableProperty]
    public partial MatiereLigne? LigneConsultee { get; set; }

    partial void OnLigneConsulteeChanged(MatiereLigne? value)
    {
        if (value is not null) _ = OuvrirApercuAsync(value);
    }

    private async Task OuvrirApercuAsync(MatiereLigne ligne)
    {
        var vm = new MatiereApercuViewModel(ligne);
        var ouvrirFiche = await ServiceModal.Instance.OuvrirAsync(vm);
        LigneConsultee = null;

        if (ouvrirFiche == true)
        {
            VoirFiche(ligne);
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    [ObservableProperty]
    public partial string TexteEnTete { get; set; } = "Chargement…";

    [ObservableProperty]
    public partial string TexteToolbar { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteTotal { get; set; } = string.Empty;

    /// <summary>Confirmation après "Modifier"/"Archiver" (2026-10-05, §53) —
    /// même mécanisme qu'EnseignantsListeViewModel/ClassesListeViewModel/
    /// StagesListeViewModel. Remise à null au rechargement suivant.</summary>
    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} matière(s) sélectionnée(s)";

    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    /// <summary>ServiceCoefficientsMatiere/ServiceAffectationsEnseignants restent en
    /// ligne (HTTP) : pas encore d'équivalent SQLite local pour ces deux domaines
    /// — écart connu (voir la même remarque sur FinancesViewModel).</summary>
    public MatieresListeViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<ICoefficientMatiereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<INiveauClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>())
    {
    }

    public MatieresListeViewModel(
        IMatiereRepository serviceMatieres, ICoefficientMatiereRepository serviceCoefficients,
        INiveauClasseRepository serviceNiveauxClasses, IAffectationEnseignantRepository serviceAffectations)
    {
        _serviceMatieres = serviceMatieres;
        _serviceCoefficients = serviceCoefficients;
        _serviceNiveauxClasses = serviceNiveauxClasses;
        _serviceAffectations = serviceAffectations;
        _ = ChargerMatieresAsync();
    }

    private async Task ChargerMatieresAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        MessageConfirmation = null;
        LigneConsultee = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des matières.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheCoefficients = _serviceCoefficients.ObtenirCoefficientsAsync(ct);
            var tacheNiveaux = _serviceNiveauxClasses.ObtenirNiveauxClassesAsync(ct);
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            await Task.WhenAll(tacheMatieres, tacheCoefficients, tacheNiveaux, tacheAffectations);

            var cycleParNiveau = tacheNiveaux.Result.ToDictionary(n => n.Id, n => n.Cycle);

            Lignes.Clear();
            foreach (var matiere in tacheMatieres.Result)
            {
                var coefficientsMatiere = tacheCoefficients.Result.Where(c => c.MatiereId == matiere.Id).ToList();
                var affectationsMatiere = tacheAffectations.Result.Where(a => a.MatiereId == matiere.Id).ToList();

                var ligne = new MatiereLigne(
                    matiere.Id, matiere.Nom, matiere.Code,
                    CalculsMatiere.CalculerCyclesAffiche(coefficientsMatiere, cycleParNiveau),
                    CalculsMatiere.CalculerCoefficientAffiche(coefficientsMatiere),
                    affectationsMatiere.Select(a => a.EnseignantId).Distinct().Count(),
                    affectationsMatiere.Select(a => a.ClasseId).Distinct().Count(),
                    matiere.EstSupprime, matiere.OrdreBulletin, matiere.GroupeBulletin, matiere.Nature);

                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MatiereLigne.EstSelectionne)) RecalculerSelection();
                };
                Lignes.Add(ligne);
            }

            TexteEnTete = tacheMatieres.Result.Count switch
            {
                0 => "Aucune matière",
                1 => "1 matière",
                _ => $"{tacheMatieres.Result.Count} matières",
            };
            TexteToolbar = $"{tacheMatieres.Result.Count} sur {tacheMatieres.Result.Count}";
            TexteTotal = tacheMatieres.Result.Count switch
            {
                0 => "Aucune matière au total",
                1 => "1 matière au total",
                _ => $"{tacheMatieres.Result.Count} matières au total",
            };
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
            OnPropertyChanged(nameof(ToutSelectionne));
            AppliquerFiltreEtTri();
        }
    }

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

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelleMatiere() => NavigationDemandee?.Invoke(this, "matieres-nouveau");

    /// <summary>"Voir la fiche" (menu "…" de chaque ligne, et bouton "Ouvrir
    /// la fiche complète" de la modale d'aperçu) : navigation réelle vers la
    /// fiche complète de la matière.</summary>
    [RelayCommand]
    private void VoirFiche(MatiereLigne ligne)
    {
        ContexteFicheMatiere.Prochain = ligne;
        NavigationDemandee?.Invoke(this, "matieres-fiche");
    }

    /// <summary>"Modifier" (menu "…" de chaque ligne) : ouvre la modale
    /// "Modifier la matière" et recharge la liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierMatiereAsync(MatiereLigne ligne)
    {
        var vm = new ModifierMatiereViewModel(ligne, _serviceMatieres);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            var nom = vm.Nom;
            await ChargerMatieresAsync();
            MessageConfirmation = $"La matière {nom} a été modifiée avec succès.";
        }
    }

    /// <summary>"Archiver" (menu "…" de chaque ligne) : supprime logiquement
    /// la matière (DELETE /api/matieres/{id}), avec confirmation.</summary>
    [RelayCommand]
    private async Task ArchiverAsync(MatiereLigne ligne)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette matière ?",
            $"{ligne.Nom} sera archivée et ne sera plus visible dans la liste des matières.",
            ct => _serviceMatieres.ArchiverMatiereAsync(ligne.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            var nom = ligne.Nom;
            await ChargerMatieresAsync();
            MessageConfirmation = $"La matière {nom} a été archivée.";
            ServiceNotifications.Instance.Succes(MessageConfirmation, async () =>
            {
                await _serviceMatieres.ReactiverMatiereAsync(ligne.Id, CancellationToken.None);
                await ChargerMatieresAsync();
                MessageConfirmation = $"La matière {nom} est de nouveau active.";
            });
        }
    }

    /// <summary>"Réactiver" (menu "…" de chaque ligne, visible seulement sur une matière
    /// archivée) : même permission que l'archivage (Point 10.1 de l'audit).</summary>
    [RelayCommand]
    private async Task ReactiverAsync(MatiereLigne ligne)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Réactiver cette matière ?",
            $"{ligne.Nom} redeviendra visible dans la liste des matières actives.",
            ct => _serviceMatieres.ReactiverMatiereAsync(ligne.Id, ct),
            texteConfirmer: "Réactiver");

        if (confirme)
        {
            var nom = ligne.Nom;
            await ChargerMatieresAsync();
            MessageConfirmation = $"La matière {nom} est de nouveau active.";
        }
    }
}
