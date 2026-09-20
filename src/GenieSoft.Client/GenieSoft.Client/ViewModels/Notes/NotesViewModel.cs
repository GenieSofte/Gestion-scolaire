using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>
/// Alimente NotesView : le contenu à 2 onglets — "Saisie des notes"
/// (reconstruit dans ce lot pour fonctionner réellement, voir la spec
/// 2026-09-20-lot-3c-notes-evaluations-design.md) et "Bulletins" (inchangé,
/// hors périmètre de ce lot — voir ConstruireLignesBulletins ci-dessous).
///
/// Onglet "Saisie des notes" — flux réel : Classe/Matière/Période pilotent
/// une vraie liste d'évaluations (ObtenirEvaluationsAsync, filtrée côté
/// client par les 3 identifiants sélectionnés — aucun filtre de ce type
/// n'existe côté Api). Choisir une évaluation bascule en mode saisie : une
/// ligne par élève inscrit dans la classe pour l'année scolaire de la
/// période sélectionnée (même croisement Inscription+Élève que
/// PresencesViewModel), avec la note déjà enregistrée pré-remplie si elle
/// existe. "Nouvelle évaluation" est un formulaire local (pas un modal) —
/// nom/type/enseignant/coefficient/note max/date, créé via
/// ServiceEvaluationsLocal.
/// </summary>
public partial class NotesViewModel : ViewModelBase
{
    private readonly IClasseRepository _serviceClasses;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IPeriodeNotationRepository _servicePeriodesNotation;
    private readonly IEleveRepository _serviceEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly ITypeEvaluationRepository _serviceTypesEvaluation;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly INoteRepository _serviceNotes;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<EvaluationApiDto> _evaluationsToutes = [];
    private IReadOnlyList<NoteApiDto> _notesToutes = [];

    // ---------- Chargement initial ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    // ---------- Sélection Classe/Matière/Période ----------

    public ObservableCollection<ClasseApiDto> ClassesDisponibles { get; } = [];
    public ObservableCollection<MatiereApiDto> MatieresDisponibles { get; } = [];
    public ObservableCollection<PeriodeNotationApiDto> PeriodesDisponibles { get; } = [];

    [ObservableProperty]
    public partial ClasseApiDto? ClasseSelectionnee { get; set; }

    [ObservableProperty]
    public partial MatiereApiDto? MatiereSelectionnee { get; set; }

    [ObservableProperty]
    public partial PeriodeNotationApiDto? PeriodeSelectionnee { get; set; }

    partial void OnClasseSelectionneeChanged(ClasseApiDto? value) => RafraichirEvaluationsDisponibles();
    partial void OnMatiereSelectionneeChanged(MatiereApiDto? value) => RafraichirEvaluationsDisponibles();
    partial void OnPeriodeSelectionneeChanged(PeriodeNotationApiDto? value) => RafraichirEvaluationsDisponibles();

    // ---------- Liste des évaluations (mode "liste") ----------

    public ObservableCollection<EvaluationApiDto> EvaluationsDisponibles { get; } = [];

    [ObservableProperty]
    public partial string TexteEvaluations { get; set; } = string.Empty;

    // ---------- Formulaire "Nouvelle évaluation" ----------

    [ObservableProperty]
    public partial bool EstFormulaireOuvert { get; set; }

    public ObservableCollection<TypeEvaluationApiDto> TypesEvaluationDisponibles { get; } = [];
    public ObservableCollection<EnseignantApiDto> EnseignantsDisponibles { get; } = [];

    [ObservableProperty]
    public partial string NouveauNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NouveauNomErreur { get; set; }

    [ObservableProperty]
    public partial TypeEvaluationApiDto? NouveauTypeSelectionne { get; set; }

    [ObservableProperty]
    public partial string? NouveauTypeErreur { get; set; }

    [ObservableProperty]
    public partial EnseignantApiDto? NouvelEnseignantSelectionne { get; set; }

    [ObservableProperty]
    public partial string? NouvelEnseignantErreur { get; set; }

    [ObservableProperty]
    public partial decimal? NouveauCoefficient { get; set; }

    [ObservableProperty]
    public partial decimal? NouvelleNoteMaximale { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? NouvelleDateEvaluation { get; set; } = DateTimeOffset.Now.Date;

    [ObservableProperty]
    public partial string? NouvelleDateErreur { get; set; }

    [ObservableProperty]
    public partial bool EstCreationEnCours { get; set; }

    [ObservableProperty]
    public partial string StatutFormulaireEvaluation { get; set; } = string.Empty;

    // ---------- Mode saisie ----------

    [ObservableProperty]
    public partial EvaluationApiDto? EvaluationSelectionnee { get; set; }

    public ObservableCollection<NoteSaisieLigne> LignesSaisie { get; } = [];

    [ObservableProperty]
    public partial bool EstEnregistrementSaisieEnCours { get; set; }

    [ObservableProperty]
    public partial string StatutSaisie { get; set; } = string.Empty;

    // ---------- Onglet "Bulletins" (inchangé) ----------

    public ObservableCollection<ClasseBulletinLigne> LignesBulletins { get; } = ConstruireLignesBulletins();

    public NotesViewModel()
        : this(
            new ServiceClassesLocal(), new ServiceMatieresLocal(), new ServicePeriodesNotationLocal(),
            new ServiceElevesLocal(), new ServiceInscriptionsLocal(), new ServiceEnseignantsLocal(),
            new ServiceTypesEvaluationLocal(), new ServiceEvaluationsLocal(), new ServiceNotesLocal())
    {
    }

    public NotesViewModel(
        IClasseRepository serviceClasses, IMatiereRepository serviceMatieres, IPeriodeNotationRepository servicePeriodesNotation,
        IEleveRepository serviceEleves, IInscriptionRepository serviceInscriptions, IEnseignantRepository serviceEnseignants,
        ITypeEvaluationRepository serviceTypesEvaluation, IEvaluationRepository serviceEvaluations, INoteRepository serviceNotes)
    {
        _serviceClasses = serviceClasses;
        _serviceMatieres = serviceMatieres;
        _servicePeriodesNotation = servicePeriodesNotation;
        _serviceEleves = serviceEleves;
        _serviceInscriptions = serviceInscriptions;
        _serviceEnseignants = serviceEnseignants;
        _serviceTypesEvaluation = serviceTypesEvaluation;
        _serviceEvaluations = serviceEvaluations;
        _serviceNotes = serviceNotes;
        _ = ChargerDonneesInitialesAsync();
    }

    private async Task ChargerDonneesInitialesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les notes.";
            EstChargement = false;
            return;
        }

        try
        {
            var classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            var matieres = await _serviceMatieres.ObtenirMatieresAsync(CancellationToken.None);
            var periodes = await _servicePeriodesNotation.ObtenirPeriodesNotationAsync(CancellationToken.None);
            _eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            _inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            var enseignants = await _serviceEnseignants.ObtenirEnseignantsAsync(CancellationToken.None);
            var typesEvaluation = await _serviceTypesEvaluation.ObtenirTypesEvaluationAsync(CancellationToken.None);
            _evaluationsToutes = await _serviceEvaluations.ObtenirEvaluationsAsync(CancellationToken.None);
            _notesToutes = await _serviceNotes.ObtenirNotesAsync(CancellationToken.None);

            ClassesDisponibles.Clear();
            foreach (var classe in classes) ClassesDisponibles.Add(classe);

            MatieresDisponibles.Clear();
            foreach (var matiere in matieres) MatieresDisponibles.Add(matiere);

            PeriodesDisponibles.Clear();
            foreach (var periode in periodes) PeriodesDisponibles.Add(periode);

            EnseignantsDisponibles.Clear();
            foreach (var enseignant in enseignants.Where(e => e.Actif)) EnseignantsDisponibles.Add(enseignant);

            TypesEvaluationDisponibles.Clear();
            foreach (var type in typesEvaluation) TypesEvaluationDisponibles.Add(type);

            EstChargement = false;
            ClasseSelectionnee = ClassesDisponibles.FirstOrDefault();
            MatiereSelectionnee = MatieresDisponibles.FirstOrDefault();
            PeriodeSelectionnee = PeriodesDisponibles.FirstOrDefault();
            if (ClasseSelectionnee is null || MatiereSelectionnee is null || PeriodeSelectionnee is null)
                RafraichirEvaluationsDisponibles();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
            EstChargement = false;
        }
        catch (DomainException ex)
        {
            ErreurChargement = ex.Message;
            EstChargement = false;
        }
    }

    /// <summary>Reconstruit EvaluationsDisponibles à partir du cache déjà
    /// chargé (aucun appel réseau), filtré sur la classe/matière/période
    /// actuellement sélectionnées. Referme le mode saisie si ouvert : changer
    /// la sélection pendant la saisie d'une évaluation qui n'est plus dans la
    /// liste filtrée n'a pas de sens.</summary>
    private void RafraichirEvaluationsDisponibles()
    {
        EvaluationSelectionnee = null;
        LignesSaisie.Clear();
        EvaluationsDisponibles.Clear();

        var classe = ClasseSelectionnee;
        var matiere = MatiereSelectionnee;
        var periode = PeriodeSelectionnee;

        if (classe is null || matiere is null || periode is null)
        {
            TexteEvaluations = "Sélectionnez une classe, une matière et une période.";
            return;
        }

        var evaluations = _evaluationsToutes
            .Where(e => e.ClasseId == classe.Id && e.MatiereId == matiere.Id && e.PeriodeId == periode.Id)
            .OrderBy(e => e.DateEvaluation)
            .ToList();

        foreach (var evaluation in evaluations) EvaluationsDisponibles.Add(evaluation);

        TexteEvaluations = evaluations.Count switch
        {
            0 => "Aucune évaluation pour cette sélection.",
            1 => "1 évaluation",
            _ => $"{evaluations.Count} évaluations",
        };
    }

    [RelayCommand]
    private void OuvrirFormulaireNouvelleEvaluation() => EstFormulaireOuvert = true;

    [RelayCommand]
    private void FermerFormulaireNouvelleEvaluation()
    {
        EstFormulaireOuvert = false;
        NouveauNom = string.Empty;
        NouveauNomErreur = null;
        NouveauTypeSelectionne = null;
        NouveauTypeErreur = null;
        NouvelEnseignantSelectionne = null;
        NouvelEnseignantErreur = null;
        NouveauCoefficient = null;
        NouvelleNoteMaximale = null;
        NouvelleDateEvaluation = DateTimeOffset.Now.Date;
        NouvelleDateErreur = null;
        StatutFormulaireEvaluation = string.Empty;
    }

    [RelayCommand]
    private async Task CreerEvaluation()
    {
        NouveauNomErreur = string.IsNullOrWhiteSpace(NouveauNom) ? "Le nom de l'évaluation est obligatoire." : null;
        NouveauTypeErreur = NouveauTypeSelectionne is null ? "Le type d'évaluation est obligatoire." : null;
        NouvelEnseignantErreur = NouvelEnseignantSelectionne is null ? "L'enseignant est obligatoire." : null;
        NouvelleDateErreur = NouvelleDateEvaluation is null ? "La date est obligatoire." : null;

        if (NouveauNomErreur is not null || NouveauTypeErreur is not null
            || NouvelEnseignantErreur is not null || NouvelleDateErreur is not null)
        {
            StatutFormulaireEvaluation = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        if (ClasseSelectionnee is null || MatiereSelectionnee is null || PeriodeSelectionnee is null)
        {
            StatutFormulaireEvaluation = "Sélectionnez une classe, une matière et une période avant de créer une évaluation.";
            return;
        }

        EstCreationEnCours = true;
        StatutFormulaireEvaluation = "Enregistrement…";
        try
        {
            var requete = new CreerEvaluationApiRequest(
                PeriodeSelectionnee.Id, ClasseSelectionnee.Id, MatiereSelectionnee.Id,
                NouvelEnseignantSelectionne!.Id, NouveauTypeSelectionne!.Id,
                NouveauNom, NouvelleDateEvaluation!.Value.Date, NouvelleNoteMaximale, NouveauCoefficient);
            await _serviceEvaluations.CreerEvaluationAsync(requete, CancellationToken.None);

            _evaluationsToutes = await _serviceEvaluations.ObtenirEvaluationsAsync(CancellationToken.None);
            RafraichirEvaluationsDisponibles();
            FermerFormulaireNouvelleEvaluation();
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaireEvaluation = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutFormulaireEvaluation = ex.Message;
        }
        finally
        {
            EstCreationEnCours = false;
        }
    }

    /// <summary>Bascule en mode saisie pour l'évaluation choisie : une ligne
    /// par élève inscrit dans la classe sélectionnée pour l'année scolaire
    /// de la période sélectionnée, avec sa note déjà enregistrée si elle
    /// existe.</summary>
    [RelayCommand]
    private void OuvrirSaisie(EvaluationApiDto evaluation)
    {
        EvaluationSelectionnee = evaluation;
        LignesSaisie.Clear();

        var classe = ClasseSelectionnee;
        var periode = PeriodeSelectionnee;
        if (classe is null || periode is null) return;

        var elevesInscrits = _inscriptions
            .Where(i => i.ClasseId == classe.Id && i.AnneeScolaireId == periode.AnneeScolaireId)
            .Select(i => _eleves.FirstOrDefault(e => e.Id == i.EleveId))
            .Where(e => e is not null)
            .Select(e => e!)
            .OrderBy(e => e.Nom).ThenBy(e => e.Prenom)
            .ToList();

        foreach (var eleve in elevesInscrits)
        {
            var noteExistante = _notesToutes.FirstOrDefault(n => n.EvaluationId == evaluation.Id && n.EleveId == eleve.Id);
            LignesSaisie.Add(new NoteSaisieLigne(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom),
                eleve.NumeroMatricule, noteExistante?.Id, noteExistante?.Valeur));
        }

        StatutSaisie = string.Empty;
    }

    [RelayCommand]
    private void RetournerALaListe()
    {
        EvaluationSelectionnee = null;
        LignesSaisie.Clear();
        StatutSaisie = string.Empty;
    }

    /// <summary>Enregistre chaque ligne dont une valeur est saisie : crée une
    /// Note si elle n'en a pas encore, modifie l'existante sinon.</summary>
    [RelayCommand]
    private async Task EnregistrerNotes()
    {
        var evaluation = EvaluationSelectionnee;
        if (evaluation is null) return;

        var aEnregistrer = LignesSaisie.Where(l => l.Valeur is not null).ToList();
        if (aEnregistrer.Count == 0)
        {
            StatutSaisie = "Aucune note à enregistrer.";
            return;
        }

        EstEnregistrementSaisieEnCours = true;
        StatutSaisie = "Enregistrement…";
        try
        {
            foreach (var ligne in aEnregistrer)
            {
                if (ligne.NoteId is { } noteId)
                {
                    await _serviceNotes.ModifierNoteAsync(noteId, new ModifierNoteApiRequest(ligne.Valeur, Absent: false, Motif: null), CancellationToken.None);
                }
                else
                {
                    var requete = new CreerNoteApiRequest(evaluation.Id, ligne.EleveId, ligne.Valeur, Absent: false);
                    var idCree = await _serviceNotes.CreerNoteAsync(requete, CancellationToken.None);
                    ligne.MarquerEnregistree(idCree);
                }
            }

            _notesToutes = await _serviceNotes.ObtenirNotesAsync(CancellationToken.None);
            StatutSaisie = $"{aEnregistrer.Count} note(s) enregistrée(s).";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutSaisie = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutSaisie = ex.Message;
        }
        finally
        {
            EstEnregistrementSaisieEnCours = false;
        }
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    /// <summary>Les 11 lignes de démonstration de l'onglet "Bulletins" —
    /// INCHANGÉ, hors périmètre de ce lot (voir la spec).</summary>
    private static ObservableCollection<ClasseBulletinLigne> ConstruireLignesBulletins() =>
    [
        new("6ème A", 52, "—", false, "Générer"),
        new("6ème B", 49, "—", false, "Générer"),
        new("5ème A", 47, "—", false, "Générer"),
        new("5ème B", 44, "—", false, "Générer"),
        new("4ème A", 41, "—", false, "Générer"),
        new("4ème B", 38, "—", false, "Générer"),
        new("3ème A", 40, "12,4", true, "Continuer"),
        new("3ème B", 36, "—", false, "Générer"),
        new("2nde A", 35, "—", false, "Générer"),
        new("1ère A", 29, "—", false, "Générer"),
        new("Terminale A", 26, "—", false, "Générer"),
    ];
}
