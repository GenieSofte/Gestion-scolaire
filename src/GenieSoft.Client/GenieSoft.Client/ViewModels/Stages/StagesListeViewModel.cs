using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Stages;

/// <summary>Filtre segmenté du tableau — dérivé, comme StageLigne.Statut :
/// "TerminesSansNote" plutôt que "Terminés" tout court, pour que ce segment
/// serve son vrai but (repérer d'un coup d'œil les stages qu'il reste à
/// noter, pas simplement "dans le passé").</summary>
public enum FiltreStatutStage
{
    Tous,
    AVenir,
    EnCours,
    TerminesSansNote,
    Evalues,

    /// <summary>Point 9.1 de l'audit (2026-10-19, mécanisme transverse Archiver/Réactiver) —
    /// tous les autres segments excluent désormais les stages archivés (ils étaient déjà
    /// exclus avant ce point, mais par un filtre au niveau du repository ; ce filtre a été
    /// retiré pour que "Réactiver" puisse retrouver un stage archivé par Id, donc l'exclusion
    /// doit maintenant être refaite ici).</summary>
    Archives,
}

/// <summary>
/// Alimente StagesListeView : le module Gestion des stages (2026-09-21,
/// recommandation UX/UI validée), réservé aux élèves d'une classe de
/// filière professionnelle (Classe.TypeEnseignement == Professionnel).
/// Même patron liste + volet de consultation que ElevesListeViewModel
/// (LigneConsultee lié en TwoWay à ListBox.SelectedItem).
///
/// Revue d'équipe du 2026-10-05 (RAPPORT.md §47, même audit que les tours
/// précédents) qui rend réels 4 éléments jusqu'ici absents de cet écran
/// (présents partout ailleurs — Élèves/Enseignants/Classes) :
/// - Recherche (<see cref="TermeRecherche"/>) : filtre réel sur élève/
///   entreprise/thème, insensible à la casse, combinée à FiltreStatut.
/// - Tri (<see cref="TrierParDateCommand"/>) : par date de début.
/// - Sélection + "Exporter" (barre de sélection groupée) : CSV réel des
///   lignes cochées (voir <see cref="ConstruireExportCsv"/>).
/// - Message de succès après "Nouveau stage"/"Modifier" (<see cref="MessageConfirmation"/>) :
///   la liste se rechargeait jusqu'alors silencieusement.
///
/// Revue d'équipe du 2026-10-05 (RAPPORT.md §52) : pagination réelle de
/// <see cref="LignesAffichees"/> (20 lignes/page), même patron qu'
/// EnseignantsListeViewModel/ElevesListeViewModel (2026-10-04) — cet écran
/// en était le seul dépourvu, invisible avant que le jeu de données ne
/// dépasse la hauteur d'un écran.
/// </summary>
public sealed partial class StagesListeViewModel : ViewModelBase
{
    // Actions affichées selon les droits (2026-10-30), mêmes droits que les services locaux.
    public bool PeutCreer { get; } = GardeDroits.Autorise(CodesPermission.StageCreer);
    public bool PeutModifier { get; } = GardeDroits.Autorise(CodesPermission.StageModifier);
    public bool PeutArchiver { get; } = GardeDroits.Autorise(CodesPermission.StageArchiver);

    private readonly IStageRepository _serviceStages;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IAnneeScolaireRepository _serviceAnnees;

    private IReadOnlyList<StageApiDto> _tousLesStages = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    public ObservableCollection<StageLigne> LignesAffichees { get; } = [];

    private IReadOnlyList<StageLigne> _toutesLesLignes = [];

    [ObservableProperty]
    public partial FiltreStatutStage FiltreStatut { get; set; } = FiltreStatutStage.Tous;

    [ObservableProperty]
    public partial StageLigne? LigneConsultee { get; set; }

    public string TexteEnTete => _toutesLesLignes.Count switch
    {
        0 => "Aucun stage enregistré",
        1 => "1 stage enregistré",
        _ => $"{_toutesLesLignes.Count} stages enregistrés",
    };

    /// <summary>Confirmation après "Nouveau stage"/"Modifier" (2026-10-05,
    /// §47) — même mécanisme qu'EnseignantsListeViewModel/ClassesListeViewModel
    /// (§42/§43). Remise à null au rechargement suivant.</summary>
    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    /// <summary>Recherche (2026-10-05, §47) : filtre sur élève/entreprise/
    /// thème, insensible à la casse, combinée à <see cref="FiltreStatut"/>
    /// plutôt que de le remplacer — même patron qu'ElevesListeViewModel/
    /// ClassesListeViewModel.</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    partial void OnTermeRechercheChanged(string value)
    {
        PageActuelle = 1;
        AppliquerFiltre();
    }

    /// <summary>Défaut à true (2026-10-05) : préserve l'ordre déjà en place
    /// avant cette revue (le plus récent en premier), au lieu de changer
    /// silencieusement un comportement existant en ajoutant ce tri.</summary>
    [ObservableProperty]
    public partial bool TriDescendant { get; set; } = true;

    [RelayCommand]
    private void TrierParDate()
    {
        TriDescendant = !TriDescendant;
        PageActuelle = 1;
        AppliquerFiltre();
    }

    /// <summary>Taille de page de <see cref="LignesAffichees"/> (2026-10-05,
    /// §52) : la liste complète est déjà chargée en mémoire (offline-first),
    /// paginer n'est qu'une découpe locale — même constante qu'
    /// EnseignantsListeViewModel/ElevesListeViewModel.</summary>
    private const int TaillePage = 20;

    /// <summary>Page courante de <see cref="LignesAffichees"/> (1-based).
    /// Recalculée/bornée par <see cref="AppliquerFiltre"/> à chaque
    /// changement de filtre/recherche/tri pour ne jamais pointer au-delà du
    /// nouveau total.</summary>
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
        AppliquerFiltre();
    }

    private bool PeutPagePrecedente() => PageActuelle > 1;

    [RelayCommand(CanExecute = nameof(PeutPageSuivante))]
    private void PageSuivante()
    {
        PageActuelle++;
        AppliquerFiltre();
    }

    private bool PeutPageSuivante() => PageActuelle < NombreDePages;

    /// <summary>Nombre de lignes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="StageLigne.EstSelectionne"/> sur n'importe quelle ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} stage(s) sélectionné(s)";

    private void RecalculerSelection() => NombreSelectionnes = _toutesLesLignes.Count(l => l.EstSelectionne);

    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in _toutesLesLignes) ligne.EstSelectionne = false;
    }

    /// <summary>"Exporter" (barre de sélection groupée, 2026-10-05, §47) :
    /// CSV réel des lignes cochées — même séparation ViewModel/code-behind
    /// et même durcissement (champs échappés) qu'ElevesListeViewModel/
    /// ConstruireExportCsv.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var selection = _toutesLesLignes.Where(l => l.EstSelectionne).ToList();
        var builder = new StringBuilder();
        builder.AppendLine("Eleve;Classe;Entreprise;ThemeStage;TuteurPedagogique;MaitreStage;DateDebut;DateFin;Statut;Note");
        foreach (var ligne in selection)
        {
            builder.AppendLine(string.Join(';',
                ChamperCsv(ligne.EleveNom),
                ChamperCsv(ligne.ClasseNom),
                ChamperCsv(ligne.NomEntreprise),
                ChamperCsv(ligne.ThemeStage),
                ChamperCsv(ligne.TuteurPedagogiqueNom),
                ChamperCsv(ligne.NomMaitreStage),
                ligne.DateDebut.ToString("yyyy-MM-dd"),
                ligne.DateFin.ToString("yyyy-MM-dd"),
                ligne.StatutLibelle,
                ligne.NoteAffichee));
        }

        var nomFichier = $"stages-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    private static string ChamperCsv(string valeur) => Utilitaires.ChampCsv.Ecrire(valeur);

    public StagesListeViewModel() : this(
        ConteneurApplication.Fournisseur.GetRequiredService<IStageRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>())
    {
    }

    public StagesListeViewModel(
        IStageRepository serviceStages, IEleveRepository serviceEleves, IClasseRepository serviceClasses,
        IEnseignantRepository serviceEnseignants, IInscriptionRepository serviceInscriptions, IAnneeScolaireRepository serviceAnnees)
    {
        _serviceStages = serviceStages;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceEnseignants = serviceEnseignants;
        _serviceInscriptions = serviceInscriptions;
        _serviceAnnees = serviceAnnees;

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        MessageConfirmation = null;
        LigneConsultee = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les stages.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheStages = _serviceStages.ObtenirStagesAsync(null, null, null, ct);
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            await Task.WhenAll(tacheStages, tacheEleves, tacheClasses, tacheEnseignants);

            _tousLesStages = tacheStages.Result;
            var nomsEleves = tacheEleves.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");
            var nomsClasses = tacheClasses.Result.ToDictionary(c => c.Id, c => c.Nom);
            var nomsEnseignants = tacheEnseignants.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");

            _toutesLesLignes = _tousLesStages
                .Select(s => new StageLigne(
                    s.Id, s.EleveId, s.ClasseId, s.AnneeScolaireId, s.EnseignantTuteurId,
                    nomsEleves.GetValueOrDefault(s.EleveId, "—"), nomsClasses.GetValueOrDefault(s.ClasseId, "—"),
                    nomsEnseignants.GetValueOrDefault(s.EnseignantTuteurId, "—"),
                    s.NomEntreprise, s.AdresseEntreprise, s.ThemeStage,
                    s.NomMaitreStage, s.TelephoneMaitreStage, s.EmailMaitreStage,
                    s.DateDebut, s.DateFin, s.NoteFinale, s.NoteSur, s.Appreciation, s.EstSupprime))
                .ToList();

            foreach (var ligne in _toutesLesLignes)
            {
                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(StageLigne.EstSelectionne)) RecalculerSelection();
                };
            }

            RecalculerSelection();
            AppliquerFiltre();
            OnPropertyChanged(nameof(TexteEnTete));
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

    partial void OnFiltreStatutChanged(FiltreStatutStage value)
    {
        PageActuelle = 1;
        AppliquerFiltre();
    }

    private void AppliquerFiltre()
    {
        var visibles = FiltreStatut switch
        {
            FiltreStatutStage.AVenir => _toutesLesLignes.Where(l => l.EstActive && l.Statut == StatutStage.AVenir),
            FiltreStatutStage.EnCours => _toutesLesLignes.Where(l => l.EstActive && l.Statut == StatutStage.EnCours),
            FiltreStatutStage.TerminesSansNote => _toutesLesLignes.Where(l => l.EstActive && l.Statut == StatutStage.TermineSansNote),
            FiltreStatutStage.Evalues => _toutesLesLignes.Where(l => l.EstActive && l.Statut == StatutStage.Evalue),
            FiltreStatutStage.Archives => _toutesLesLignes.Where(l => l.EstArchive),
            _ => _toutesLesLignes.Where(l => l.EstActive),
        };

        if (!string.IsNullOrWhiteSpace(TermeRecherche))
        {
            visibles = visibles.Where(l =>
                l.EleveNom.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase) ||
                l.NomEntreprise.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase) ||
                l.ThemeStage.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase));
        }

        visibles = TriDescendant
            ? visibles.OrderByDescending(l => l.DateDebut)
            : visibles.OrderBy(l => l.DateDebut);

        var visiblesListe = visibles.ToList();
        var total = visiblesListe.Count;
        NombreDePages = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        if (PageActuelle > NombreDePages) PageActuelle = NombreDePages;
        if (PageActuelle < 1) PageActuelle = 1;

        var idConsultee = LigneConsultee?.Id;
        LignesAffichees.Clear();
        foreach (var ligne in visiblesListe.Skip((PageActuelle - 1) * TaillePage).Take(TaillePage))
            LignesAffichees.Add(ligne);
        LigneConsultee = idConsultee is { } id ? LignesAffichees.FirstOrDefault(l => l.Id == id) : null;

        TexteAffichage = total == 0
            ? "Aucun stage"
            : $"Affichage de {(PageActuelle - 1) * TaillePage + 1} à {Math.Min(PageActuelle * TaillePage, total)} sur {total} stage(s)";
    }

    [RelayCommand]
    private void FermerConsultation() => LigneConsultee = null;

    [RelayCommand]
    private async Task NouveauStageAsync()
    {
        var vm = new StageViewModel(_serviceEleves, _serviceClasses, _serviceEnseignants, _serviceInscriptions, _serviceAnnees, _serviceStages);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            var nomEleve = vm.EleveNomAffiche;
            await ChargerAsync();
            MessageConfirmation = $"Le stage de {nomEleve} a été enregistré avec succès.";
        }
    }

    [RelayCommand]
    private async Task ModifierAsync(StageLigne ligne)
    {
        var stage = _tousLesStages.FirstOrDefault(s => s.Id == ligne.Id);
        if (stage is null) return;

        var vm = new StageViewModel(
            _serviceEleves, _serviceClasses, _serviceEnseignants, _serviceInscriptions, _serviceAnnees, _serviceStages,
            stage, ligne.EleveNom, ligne.ClasseNom);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            var nomEleve = ligne.EleveNom;
            await ChargerAsync();
            MessageConfirmation = $"Le stage de {nomEleve} a été modifié avec succès.";
        }
    }

    [RelayCommand]
    private async Task ArchiverAsync(StageLigne ligne)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver ce stage ?",
            $"Le stage de {ligne.EleveNom} chez {ligne.NomEntreprise} sera archivé et retiré de la liste.",
            ct => _serviceStages.ArchiverStageAsync(ligne.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            var nomEleve = ligne.EleveNom;
            await ChargerAsync();
            MessageConfirmation = $"Le stage de {nomEleve} a été archivé.";
            ServiceNotifications.Instance.Succes(MessageConfirmation, async () =>
            {
                await _serviceStages.ReactiverStageAsync(ligne.Id, CancellationToken.None);
                await ChargerAsync();
                MessageConfirmation = $"Le stage de {nomEleve} est de nouveau actif.";
            });
        }
    }

    /// <summary>"Réactiver" (volet de consultation, visible seulement sur un stage
    /// archivé) : même permission que l'archivage (Point 9.1 de l'audit).</summary>
    [RelayCommand]
    private async Task ReactiverAsync(StageLigne ligne)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Réactiver ce stage ?",
            $"Le stage de {ligne.EleveNom} chez {ligne.NomEntreprise} redeviendra visible dans la liste.",
            ct => _serviceStages.ReactiverStageAsync(ligne.Id, ct),
            texteConfirmer: "Réactiver");

        if (confirme)
        {
            var nomEleve = ligne.EleveNom;
            await ChargerAsync();
            MessageConfirmation = $"Le stage de {nomEleve} est de nouveau actif.";
        }
    }
}
