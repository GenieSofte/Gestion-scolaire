using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using GenieSoft.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale de création/modification d'un créneau d'emploi du temps (module
/// Emploi du temps, 2026-09-21, recommandation UX/UI validée) — POST/PUT
/// /api/creneaux-edt existaient déjà côté Api sans appelant client (voir
/// ICreneauEdtRepository). Un seul ViewModel pour les deux modes : la classe
/// est éditable à la création (ComboBox) mais fixe à la modification
/// (CreneauEdt.Modifier() côté domaine ne prend d'ailleurs pas ClasseId en
/// paramètre — attribut structurel, pas descriptif, même convention que
/// Classe.Cycle/TypeFiliereId ailleurs dans ce projet).
///
/// Détection de conflit (Point 8.1 de l'audit, 2026-10-22) : BLOQUANTE. La
/// classe, l'enseignant et la salle ne peuvent pas être pris deux fois au même
/// moment (DisponibiliteCreneaux) ; le message dit quelle ressource, quel jour
/// et quelle plage, et « Enregistrer » est grisé tant qu'il est affiché. Elle
/// était auparavant purement informative et ne comparait jamais la classe. Le
/// service local refait le même contrôle sur la base au moment d'écrire (c'est
/// lui qui garantit la règle) ; ici elle est recalculée en continu (OnXChanged)
/// à partir de l'instantané de créneaux transmis par l'écran appelant à
/// l'ouverture — pas d'appel supplémentaire pour la réponse en direct.
///
/// Revue d'équipe du 2026-10-05 (module Emploi du temps, structuration
/// "adaptable à toute école") :
/// - Les 7 jours (CreneauEdt/CreerCreneauValidator/ModifierCreneauValidator
///   valident déjà 1 à 7) sont désormais tous sélectionnables — Dimanche
///   manquait uniquement ici, verrou d'interface pur, aucune donnée
///   n'empêchait une école y programmant des cours.
/// - Horaires élargis à 5h-23h (était 6h-20h) et resserrés à un pas de
///   15 min (était 30 min) : un créneau d'1h ou de 2h, une récréation de
///   30 min ou d'1h sont déjà représentables aujourd'hui (HeureDebut/
///   HeureFin libres côté domaine) — élargir/resserrer ce sélecteur couvre
///   aussi les écoles qui commencent avant 6h, finissent après 20h, ou
///   calent leurs cours sur un quart d'heure (ex. reprise à 8h15, cours de
///   45 min). Aucune nouvelle notion de "grille horaire type" introduite :
///   ce serait de la complexité ajoutée pour une flexibilité déjà présente
///   dans les données.
/// - <see cref="EnregistrerAsync"/> catche désormais aussi DomainException —
///   même défaut, même cause que le plantage corrigé le 2026-10-01 dans
///   MatieresFicheViewModel.AjouterCoefficientAsync (ServiceCreneauxEdtLocal
///   lève DomainException("Créneau introuvable.") si le créneau a été
///   archivé entre l'ouverture de cette modale et "Enregistrer").
/// - "Archiver" (<see cref="ConfirmerArchivageAsync"/>) : capacité ajoutée
///   de bout en bout (Domaine : MarquerSupprime existait déjà ; Application/
///   Api/Client : rien n'existait). Confirmation INLINE
///   (<see cref="DemandeConfirmationArchivage"/>) plutôt qu'une deuxième
///   modale (ConfirmationViewModel) : ServiceModal n'autorise qu'une seule
///   modale active à la fois (voir ServiceModal.OuvrirAsync) — cette modale
///   de modification EST déjà la modale active, en ouvrir une deuxième par-
///   dessus lèverait une InvalidOperationException.
/// </summary>
public sealed partial class CreneauEdtViewModel : ModalViewModelBase<bool>
{
    private static readonly string[] LibellesJours = ["Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi", "Samedi", "Dimanche"];

    private static readonly IReadOnlyList<CreneauHoraireOption> HorairesDisponibles = ConstruireHoraires();

    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAnneeScolaireRepository _serviceAnnees;
    private readonly IAffectationEnseignantRepository? _serviceAffectations;
    private List<SujetEdtOption> _toutesMatieres = [];
    private List<SujetEdtOption> _tousEnseignants = [];
    private List<AffectationEnseignantApiDto>? _affectations;
    private Dictionary<Guid, Guid> _anneeParClasse = [];

    private readonly IReadOnlyList<CreneauEdtApiDto> _creneauxExistants;
    private readonly CreneauEdtApiDto? _creneauAModifier;
    private readonly Guid? _classeIdPreselectionnee;
    private readonly Guid? _enseignantIdPreselectionne;
    private Guid _anneeScolaireActiveId;

    public bool EstCreation { get; }
    public string Titre => EstCreation ? "Nouveau créneau" : "Modifier le créneau";

    /// <summary>Nom de la classe affiché en lecture seule à la modification
    /// (voir le commentaire de tête : la classe n'est pas modifiable une
    /// fois le créneau créé).</summary>
    public string? ClasseNomAffiche { get; }

    public ObservableCollection<SujetEdtOption> ClassesDisponibles { get; } = [];
    public ObservableCollection<SujetEdtOption> MatieresDisponibles { get; } = [];
    public ObservableCollection<SujetEdtOption> EnseignantsDisponibles { get; } = [];
    public IReadOnlyList<string> JoursDisponibles => LibellesJours;
    public IReadOnlyList<CreneauHoraireOption> Horaires => HorairesDisponibles;

    [ObservableProperty]
    public partial SujetEdtOption? ClasseSelectionnee { get; set; }

    [ObservableProperty]
    public partial SujetEdtOption? MatiereSelectionnee { get; set; }

    [ObservableProperty]
    public partial SujetEdtOption? EnseignantSelectionne { get; set; }

    [ObservableProperty]
    public partial int JourIndex { get; set; }

    [ObservableProperty]
    public partial CreneauHoraireOption? HeureDebutSelectionnee { get; set; }

    [ObservableProperty]
    public partial CreneauHoraireOption? HeureFinSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? Salle { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutEnregistrer))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutEnregistrer))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    /// <summary>Ce qui empêche d'enregistrer : la classe, l'enseignant ou la salle déjà pris à ce
    /// moment-là (jour et plage compris). Null quand tout est libre.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutEnregistrer))]
    public partial string? MessageConflit { get; set; }

    /// <summary>Le bouton « Enregistrer » est grisé tant qu'un conflit est affiché (Point 8.1).</summary>
    public bool PeutEnregistrer => !EstChargement && !EstEnCours && MessageConflit is null;

    /// <summary>true seulement en modification (voir le commentaire de
    /// tête) : archiver un créneau qui n'existe pas encore n'a pas de sens.</summary>
    public bool PeutArchiver => !EstCreation;

    [ObservableProperty]
    public partial bool DemandeConfirmationArchivage { get; set; }

    /// <summary>true seulement après un archivage réussi — permet à
    /// EmploiDuTempsViewModel (seul lecteur de cette propriété) de poser un
    /// message de confirmation distinct de celui d'un "Enregistrer" classique
    /// sans élargir le contrat générique ModalViewModelBase&lt;bool&gt;.</summary>
    public bool ArchiveReussi { get; private set; }

    /// <summary>Construit la modale en mode CRÉATION avec les services réels
    /// de l'application. L'une des deux présélections (classe ou enseignant)
    /// vient du contexte d'où l'écran a été ouvert (vue "Par classe" ou "Par
    /// enseignant") — jamais les deux à la fois.</summary>
    /// <summary>Période affichée à l'écran : le créneau créé y est rattaché (null = le service choisit, voir ServiceCreneauxEdtLocal).</summary>
    public Guid? PeriodeEdtId { get; init; }

    public CreneauEdtViewModel(IReadOnlyList<CreneauEdtApiDto> creneauxExistants, SujetEdtOption? classePreselectionnee, SujetEdtOption? enseignantPreselectionne)
        : this(creneauxExistants, classePreselectionnee, enseignantPreselectionne,
            ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>())
    {
    }

    /// <summary>Construit la modale en mode CRÉATION avec des repositories
    /// injectés — même convention que les autres ViewModels de ce projet
    /// (EmploiDuTempsViewModel, ModifierPeriodeNotationViewModel, etc.) :
    /// permet de tester ce ViewModel avec des fakes sans appel réseau.</summary>
    public CreneauEdtViewModel(
        IReadOnlyList<CreneauEdtApiDto> creneauxExistants, SujetEdtOption? classePreselectionnee, SujetEdtOption? enseignantPreselectionne,
        ICreneauEdtRepository serviceCreneaux, IMatiereRepository serviceMatieres, IEnseignantRepository serviceEnseignants,
        IClasseRepository serviceClasses, IAnneeScolaireRepository serviceAnnees, IAffectationEnseignantRepository? serviceAffectations = null)
        : this(serviceCreneaux, serviceMatieres, serviceEnseignants, serviceClasses, serviceAnnees, serviceAffectations)
    {
        EstCreation = true;
        _creneauxExistants = creneauxExistants;
        _classeIdPreselectionnee = classePreselectionnee?.Id;
        _enseignantIdPreselectionne = enseignantPreselectionne?.Id;
        JourIndex = 0;
        HeureDebutSelectionnee = HorairesDisponibles.First(h => h.Valeur == TimeSpan.FromHours(8));
        HeureFinSelectionnee = HorairesDisponibles.First(h => h.Valeur == TimeSpan.FromHours(9));

        _ = ChargerAsync();
    }

    /// <summary>Construit la modale en mode MODIFICATION avec les services
    /// réels de l'application.</summary>
    public CreneauEdtViewModel(IReadOnlyList<CreneauEdtApiDto> creneauxExistants, CreneauEdtApiDto creneauAModifier, string classeNomAffiche)
        : this(creneauxExistants, creneauAModifier, classeNomAffiche,
            ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>())
    {
    }

    /// <summary>Construit la modale en mode MODIFICATION avec des
    /// repositories injectés — voir le commentaire du constructeur de
    /// création équivalent.</summary>
    public CreneauEdtViewModel(
        IReadOnlyList<CreneauEdtApiDto> creneauxExistants, CreneauEdtApiDto creneauAModifier, string classeNomAffiche,
        ICreneauEdtRepository serviceCreneaux, IMatiereRepository serviceMatieres, IEnseignantRepository serviceEnseignants,
        IClasseRepository serviceClasses, IAnneeScolaireRepository serviceAnnees, IAffectationEnseignantRepository? serviceAffectations = null)
        : this(serviceCreneaux, serviceMatieres, serviceEnseignants, serviceClasses, serviceAnnees, serviceAffectations)
    {
        EstCreation = false;
        _creneauxExistants = creneauxExistants;
        _creneauAModifier = creneauAModifier;
        ClasseNomAffiche = classeNomAffiche;

        _ = ChargerAsync();
    }

    private CreneauEdtViewModel(
        ICreneauEdtRepository serviceCreneaux, IMatiereRepository serviceMatieres, IEnseignantRepository serviceEnseignants,
        IClasseRepository serviceClasses, IAnneeScolaireRepository serviceAnnees, IAffectationEnseignantRepository? serviceAffectations)
    {
        _serviceAffectations = serviceAffectations;
        _serviceCreneaux = serviceCreneaux;
        _serviceMatieres = serviceMatieres;
        _serviceEnseignants = serviceEnseignants;
        _serviceClasses = serviceClasses;
        _serviceAnnees = serviceAnnees;
        _creneauxExistants = [];
    }

    /// <summary>5h-23h par pas de 15 min (était 6h-20h par pas de 30 min —
    /// voir le commentaire de tête) : assez large et assez fin pour que
    /// n'importe quelle école y cale ses propres horaires (cours d'1h ou de
    /// 2h, récréation de 30 min ou d'1h, reprise décalée sur un quart
    /// d'heure), sans jamais imposer une organisation particulière.</summary>
    private static IReadOnlyList<CreneauHoraireOption> ConstruireHoraires()
    {
        var horaires = new List<CreneauHoraireOption>();
        for (var minutes = 5 * 60; minutes <= 23 * 60; minutes += 15)
        {
            var valeur = TimeSpan.FromMinutes(minutes);
            horaires.Add(new CreneauHoraireOption(valeur, valeur.Minutes == 0 ? $"{valeur.Hours}h00" : $"{valeur.Hours}h{valeur.Minutes:D2}"));
        }
        return horaires;
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        MessageErreur = null;

        try
        {
            var ct = CancellationToken.None;
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheAnnees = _serviceAnnees.ObtenirAnneesScolairesAsync(ct);
            await Task.WhenAll(tacheClasses, tacheMatieres, tacheEnseignants, tacheAnnees);

            // !EstSupprime (Point 10.1 de l'audit, 2026-10-19) : une matière archivée ne doit
            // plus être proposable pour un NOUVEAU créneau (même garde déjà posée côté serveur,
            // CreerCreneauHandler/ModifierCreneauHandler).
            _toutesMatieres = tacheMatieres.Result.Where(m => !m.EstSupprime).OrderBy(m => m.Nom).Select(m => new SujetEdtOption(m.Id, m.Nom)).ToList();
            _tousEnseignants = tacheEnseignants.Result.Where(e => e.Actif).OrderBy(e => e.Nom).Select(e => new SujetEdtOption(e.Id, $"{e.Prenom} {e.Nom}")).ToList();
            _anneeParClasse = tacheClasses.Result.ToDictionary(c => c.Id, c => c.AnneeScolaireId);
            _affectations = _serviceAffectations is null ? null : (await _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct)).ToList();
            _anneeScolaireActiveId = AnneeActive.Pour(tacheAnnees.Result, DateTime.Today)?.Id ?? Guid.Empty; // Travail 24c

            // Travail 24c : en création, les classes non archivées de l'année affichée (la classe préparée pour l'année suivante porte
            // le même nom). En modification le champ est masqué : la classe du créneau doit seulement y figurer.
            var classes = EstCreation ? ListeEnCascade.ClassesDeLAnneeAffichee(tacheClasses.Result) : tacheClasses.Result.OrderBy(c => c.Nom);
            // Travail 23 : ouvert depuis la vue d'un enseignant, seules les classes où il enseigne.
            if (EstCreation && _enseignantIdPreselectionne is { } prof && _affectations is not null)
                classes = classes.Where(c => _affectations.Any(a => a.ClasseId == c.Id && a.EnseignantId == prof && a.AnneeScolaireId == c.AnneeScolaireId));
            ClassesDisponibles.Clear();
            foreach (var classe in classes)
                ClassesDisponibles.Add(new SujetEdtOption(classe.Id, classe.Nom));

            if (!EnCascade)
            {
                // Sans les affectations (tests anciens) : toutes les matières et tous les enseignants, comme avant.
                foreach (var m in _toutesMatieres) MatieresDisponibles.Add(m);
                foreach (var e in _tousEnseignants) EnseignantsDisponibles.Add(e);
            }

            if (EstCreation)
            {
                ClasseSelectionnee = _classeIdPreselectionnee is { } classeId ? ClassesDisponibles.FirstOrDefault(o => o.Id == classeId) : null;
                if (!EnCascade)
                    EnseignantSelectionne = _enseignantIdPreselectionne is { } enseignantId ? EnseignantsDisponibles.FirstOrDefault(o => o.Id == enseignantId) : null;
            }
            else if (_creneauAModifier is { } creneau)
            {
                ClasseSelectionnee = ClassesDisponibles.FirstOrDefault(o => o.Id == creneau.ClasseId);
                if (!EnCascade)
                {
                    MatiereSelectionnee = MatieresDisponibles.FirstOrDefault(o => o.Id == creneau.MatiereId);
                    EnseignantSelectionne = EnseignantsDisponibles.FirstOrDefault(o => o.Id == creneau.EnseignantId);
                }
                JourIndex = creneau.JourSemaine - 1;
                HeureDebutSelectionnee = HorairesDisponibles.FirstOrDefault(h => h.Valeur == creneau.HeureDebut);
                HeureFinSelectionnee = HorairesDisponibles.FirstOrDefault(h => h.Valeur == creneau.HeureFin);
                Salle = creneau.Salle;
            }

            RecalculerMatieres();
            RecalculerConflit();
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
            OnPropertyChanged(nameof(AideMatiere));
            OnPropertyChanged(nameof(AideEnseignant));
        }
    }

    partial void OnJourIndexChanged(int value) => RecalculerConflit();
    partial void OnHeureDebutSelectionneeChanged(CreneauHoraireOption? value) => RecalculerConflit();
    partial void OnHeureFinSelectionneeChanged(CreneauHoraireOption? value) => RecalculerConflit();
    partial void OnClasseSelectionneeChanged(SujetEdtOption? value)
    {
        RecalculerMatieres();
        RecalculerConflit();
    }

    partial void OnMatiereSelectionneeChanged(SujetEdtOption? value) => RecalculerEnseignants();
    partial void OnEnseignantSelectionneChanged(SujetEdtOption? value)
    {
        OnPropertyChanged(nameof(AideEnseignant));
        RecalculerConflit();
    }

    // ── Travail 23 : classe → matière → enseignant, d'après les affectations de la classe sur son année ──

    /// <summary>Faux seulement sans service d'affectations (anciens tests) : les listes restent complètes.</summary>
    private bool EnCascade => _affectations is not null;

    private HashSet<Guid> _matieresCompatibles = [];
    private HashSet<Guid> _enseignantsCompatibles = [];

    public bool MatiereActive => !EnCascade || ClasseSelectionnee is not null;
    public bool EnseignantActif => !EnCascade || MatiereSelectionnee is not null;

    public string? AideMatiere => !EnCascade || EstChargement ? null
        : ClasseSelectionnee is null ? "Choisissez d'abord une classe."
        : MatieresDisponibles.Count == 0 ? $"Aucune matière n'est affectée à {ClasseSelectionnee.Nom}{(_enseignantIdPreselectionne is null ? "" : " pour cet enseignant")}. Faites l'affectation dans la fiche de la classe."
        : MatiereSelectionnee is { } m && !_matieresCompatibles.Contains(m.Id) ? "Cette matière n'est plus affectée à la classe : choisissez-en une autre."
        : null;

    public string? AideEnseignant => !EnCascade || EstChargement ? null
        : MatiereSelectionnee is null ? "Choisissez d'abord une matière."
        : EnseignantsDisponibles.Count == 0 ? $"Aucun enseignant n'est affecté à « {MatiereSelectionnee.Nom} » dans cette classe. Faites l'affectation dans la fiche de la classe."
        : EnseignantSelectionne is { } e && !_enseignantsCompatibles.Contains(e.Id) ? "Cet enseignant n'est plus affecté à cette matière dans la classe : choisissez-en un autre."
        : null;

    private IEnumerable<AffectationEnseignantApiDto> AffectationsDeLaClasse() =>
        ClasseSelectionnee is { } c && _affectations is not null && _anneeParClasse.TryGetValue(c.Id, out var annee)
            ? _affectations.Where(a => a.ClasseId == c.Id && a.AnneeScolaireId == annee)
            : [];

    /// <summary>Les options compatibles, plus la valeur d'origine d'un créneau modifié (signalée, jamais retirée en silence).</summary>
    private static List<SujetEdtOption> AvecOrigine(List<SujetEdtOption> options, IEnumerable<SujetEdtOption> toutes, Guid? origine)
    {
        if (origine is { } id && options.All(o => o.Id != id) && toutes.FirstOrDefault(o => o.Id == id) is { } o) options.Add(o);
        return options;
    }

    private void RecalculerMatieres()
    {
        if (!EnCascade) return;
        var affectations = AffectationsDeLaClasse().Where(a => !EstCreation || _enseignantIdPreselectionne is null || a.EnseignantId == _enseignantIdPreselectionne);
        _matieresCompatibles = affectations.Select(a => a.MatiereId).ToHashSet();
        var origine = ClasseSelectionnee?.Id == _creneauAModifier?.ClasseId ? _creneauAModifier?.MatiereId : null;
        var options = AvecOrigine(_toutesMatieres.Where(m => _matieresCompatibles.Contains(m.Id)).ToList(), _toutesMatieres, origine);
        var voulue = MatiereSelectionnee?.Id ?? origine;
        MatiereSelectionnee = ListeEnCascade.Remplir(MatieresDisponibles, options, o => o.Id == voulue);
        RecalculerEnseignants();
        OnPropertyChanged(nameof(MatiereActive));
        OnPropertyChanged(nameof(AideMatiere));
    }

    private void RecalculerEnseignants()
    {
        if (!EnCascade) return;
        _enseignantsCompatibles = MatiereSelectionnee is { } m
            ? AffectationsDeLaClasse().Where(a => a.MatiereId == m.Id).Select(a => a.EnseignantId).ToHashSet()
            : [];
        var origine = MatiereSelectionnee is not null && MatiereSelectionnee.Id == _creneauAModifier?.MatiereId ? _creneauAModifier?.EnseignantId : null;
        var options = MatiereSelectionnee is null ? [] : AvecOrigine(_tousEnseignants.Where(e => _enseignantsCompatibles.Contains(e.Id)).ToList(), _tousEnseignants, origine);
        var voulu = EnseignantSelectionne?.Id ?? origine ?? _enseignantIdPreselectionne;
        EnseignantSelectionne = ListeEnCascade.Remplir(EnseignantsDisponibles, options, o => o.Id == voulu);
        OnPropertyChanged(nameof(EnseignantActif));
        OnPropertyChanged(nameof(AideEnseignant));
        OnPropertyChanged(nameof(AideMatiere));
    }
    partial void OnSalleChanged(string? value) => RecalculerConflit();

    /// <summary>Point 8.1 de l'audit : la classe, l'enseignant et la salle sont tous vérifiés (la
    /// classe ne l'était jamais) et le résultat bloque l'enregistrement. Le service local refait le
    /// même contrôle sur la base au moment d'écrire ; celui-ci donne la réponse en direct, sans
    /// attendre le clic. Une année différente ou un horaire incohérent (fin avant début, déjà
    /// signalé à l'enregistrement) ne produisent pas de conflit.</summary>
    private void RecalculerConflit()
    {
        if (HeureDebutSelectionnee is null || HeureFinSelectionnee is null ||
            HeureFinSelectionnee.Valeur <= HeureDebutSelectionnee.Valeur)
        {
            MessageConflit = null;
            return;
        }

        var conflits = DisponibiliteCreneaux.Rechercher(
            _creneauxExistants,
            ClasseSelectionnee?.Id ?? Guid.Empty,
            EnseignantSelectionne?.Id ?? Guid.Empty,
            Salle,
            _creneauAModifier?.AnneeScolaireId ?? _anneeScolaireActiveId,
            JourIndex + 1,
            HeureDebutSelectionnee.Valeur,
            HeureFinSelectionnee.Valeur,
            _creneauAModifier?.Id);

        MessageConflit = conflits.Count == 0 ? null : string.Join(" ", conflits.Select(c => c.Message));
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        MessageErreur = null;

        if (ClasseSelectionnee is null || MatiereSelectionnee is null || EnseignantSelectionne is null ||
            HeureDebutSelectionnee is null || HeureFinSelectionnee is null)
        {
            MessageErreur = "Sélectionnez une classe, une matière, un enseignant et un horaire.";
            return;
        }

        if (HeureFinSelectionnee.Valeur <= HeureDebutSelectionnee.Valeur)
        {
            MessageErreur = "L'heure de fin doit être postérieure à l'heure de début.";
            return;
        }

        // Le bouton est grisé pendant un conflit, mais « Entrée » ou une commande appelée directement
        // ne passent pas par lui : le refus est aussi posé ici.
        RecalculerConflit();
        if (MessageConflit is not null)
        {
            MessageErreur = "Le créneau n'a pas été enregistré. Changez le jour, l'horaire, l'enseignant ou la salle.";
            return;
        }

        EstEnCours = true;
        try
        {
            var ct = CancellationToken.None;
            var jour = JourIndex + 1;
            var salle = string.IsNullOrWhiteSpace(Salle) ? null : Salle;

            if (EstCreation)
            {
                await _serviceCreneaux.CreerCreneauAsync(new CreerCreneauApiRequest(
                    ClasseSelectionnee.Id, MatiereSelectionnee.Id, EnseignantSelectionne.Id, _anneeScolaireActiveId,
                    jour, HeureDebutSelectionnee.Valeur, HeureFinSelectionnee.Valeur, salle, PeriodeEdtId), ct);
            }
            else
            {
                await _serviceCreneaux.ModifierCreneauAsync(_creneauAModifier!.Id, new ModifierCreneauApiRequest(
                    MatiereSelectionnee.Id, EnseignantSelectionne.Id, jour, HeureDebutSelectionnee.Valeur, HeureFinSelectionnee.Valeur, salle), ct);
            }

            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (DomainException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler() => Fermer(false);

    [RelayCommand]
    private void DemanderArchivage() => DemandeConfirmationArchivage = true;

    [RelayCommand]
    private void AnnulerArchivage() => DemandeConfirmationArchivage = false;

    [RelayCommand]
    private async Task ConfirmerArchivageAsync()
    {
        if (_creneauAModifier is null) return;

        MessageErreur = null;
        EstEnCours = true;
        try
        {
            await _serviceCreneaux.ArchiverCreneauAsync(_creneauAModifier.Id, CancellationToken.None);
            ArchiveReussi = true;
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (DomainException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
            DemandeConfirmationArchivage = false;
        }
    }
}
