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
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using GenieSoft.Client.ViewModels.Enseignants;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels;

/// <summary>Une classe assignée à l'enseignant du tableau de bord consulté,
/// avec son effectif réel (compté via les inscriptions de la même année
/// scolaire que l'affectation).</summary>
public sealed record ClasseEnseignantLigne(Guid ClasseId, string Nom, string? Salle, int EffectifEleves, bool ProfesseurPrincipal)
{
    /// <summary>"1 élève" au singulier, "N élèves" sinon (accord du pluriel,
    /// revue finale de branche M12).</summary>
    public string EffectifAffiche => EffectifEleves == 1 ? "1 élève" : $"{EffectifEleves} élèves";

    /// <summary>" · Salle" seulement si Salle est renseignée — évite un
    /// séparateur orphelin en fin de ligne quand Salle est null/vide (M12).</summary>
    public string SalleAffichee => string.IsNullOrEmpty(Salle) ? "" : $" · {Salle}";
}

/// <summary>Un créneau de l'emploi du temps du jour, prêt à l'affichage.</summary>
public sealed record CreneauAujourdhuiLigne(string HeureAffichee, string Classe, string? Salle);

/// <summary>
/// Alimente TableauDeBordEnseignantView : le tableau de bord d'un enseignant,
/// atteint depuis EnseignantsFicheViewModel.VoirTableauDeBordCommand.
///
/// Câblée le 2026-09-23 (câblage sur données réelles, voir
/// docs/superpowers/specs/2026-09-23-tableau-de-bord-enseignant-design.md) :
/// l'identité et les classes viennent de ContexteTableauDeBordEnseignant.Prochain.
///
/// Audit équipe pluridisciplinaire (RAPPORT.md) : repli "Zeinabou Moussa"
/// remplacé par un repli neutre ("Enseignant", jamais une identité fictive
/// précise) ; eyebrow établissement/année et "Aujourd'hui · {jour}" rendus
/// réels (mêmes sources que TableauDeBordViewModel/admin) ; la carte
/// "Absences à traiter" est désormais câblée (IPresenceRepository, filtrée
/// sur les classes de l'enseignant — l'écran ClassesFicheView qu'elle
/// pointait vers l'origine existe depuis longtemps, "décision de portée
/// actée" n'avait plus lieu d'être) ; les 5 boutons/cartes sans Command sont
/// désormais de vraies navigations.
/// </summary>
public sealed partial class TableauDeBordEnseignantViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly IPresenceRepository _servicePresences;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly EnseignantLigne? _enseignant;
    private readonly Guid _enseignantId;

    /// <summary>Classes complètes (Cycle/TypeEnseignement/Capacite/…) de
    /// l'enseignant, indexées par Id — posées par
    /// ChargerAffectationsClassesEtCreneauxAsync, lues par VoirClasse pour
    /// construire un ClasseCarte fidèle avant de naviguer vers la fiche.</summary>
    private Dictionary<Guid, ClasseApiDto> _classesParId = [];

    /// <summary>Même rôle que TableauDeBordViewModel._delaiJustificationJours
    /// (admin) : chargé depuis l'établissement, 5 jours en repli.</summary>
    private int _delaiJustificationJours = 5;

    public string NomAffiche { get; }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    /// <summary>Voir le commentaire de tête — jusqu'ici un littéral XAML
    /// ("Complexe Scolaire Le Sahel · Année 2026–2027"), sans rapport avec
    /// l'établissement réellement connecté.</summary>
    [ObservableProperty]
    public partial string EtablissementEtAnneeAffiche { get; set; } = "…";

    /// <summary>"Aujourd'hui · lundi" était un littéral XAML figé, affiché
    /// quel que soit le jour réel — calculé une seule fois à la
    /// construction (le jour ne change jamais pendant qu'un tableau de bord
    /// reste affiché).</summary>
    public string JourAujourdhuiAffiche { get; } =
        $"Aujourd'hui · {DateTime.Now.ToString("dddd", CultureInfo.GetCultureInfo("fr-FR"))}";

    [ObservableProperty]
    public partial string? ErreurChargement { get; set; }

    [ObservableProperty]
    public partial int NombreAbsencesATraiter { get; set; }

    [ObservableProperty]
    public partial string DetailAbsencesATraiter { get; set; } = "…";

    /// <summary>Phrase complète de la carte "Attention requise" — jusqu'ici
    /// "3 absences et retards de 3ème A en attente de justification" figé en
    /// XAML (2 Runs gras/normal). Composée ici en une seule chaîne (perd
    /// l'emphase en gras du nombre, acceptable pour un texte entièrement
    /// calculé) plutôt que de jongler avec 2 Runs sur un cas à zéro absence
    /// qui ne se formule pas pareil ("de {classes}" n'a pas de sens sans
    /// classe concernée).</summary>
    [ObservableProperty]
    public partial string PhraseAttentionAbsences { get; set; } = "…";

    /// <summary>"Délai de justification : N jours" — N venait d'un littéral
    /// XAML ("5 jours"), sans rapport avec le délai réellement configuré
    /// (EtablissementApiDto.DelaiJustificationAbsenceJours, Paramètres &gt;
    /// Académique) ni avec la fenêtre de calcul ci-dessus (qui, elle,
    /// restait sur 5 jours en dur — les deux sont désormais la même
    /// valeur).</summary>
    [ObservableProperty]
    public partial string TexteDelaiJustification { get; set; } = "Délai de justification : 5 jours";

    public ObservableCollection<ClasseEnseignantLigne> MesClasses { get; } = [];

    public string ClassesResumeAffiche => MesClasses.Count == 0 ? "—" : string.Join(" · ", MesClasses.Select(c => c.Nom));

    public int ElevesSuivisTotal => MesClasses.Sum(c => c.EffectifEleves);

    public string ElevesSuivisDetailAffiche =>
        MesClasses.Count == 0 ? "—" : string.Join(" · ", MesClasses.Select(c => $"{c.EffectifEleves} en {c.Nom}"));

    public ObservableCollection<CreneauAujourdhuiLigne> CreneauxAujourdhui { get; } = [];

    public int CoursAujourdhuiCount => CreneauxAujourdhui.Count;

    [ObservableProperty]
    public partial int EvaluationsEnBrouillonCount { get; set; }

    public TableauDeBordEnseignantViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEvaluationRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IPresenceRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>())
    {
    }

    public TableauDeBordEnseignantViewModel(
        IAffectationEnseignantRepository serviceAffectations,
        IClasseRepository serviceClasses,
        IInscriptionRepository serviceInscriptions,
        ICreneauEdtRepository serviceCreneaux,
        IEvaluationRepository serviceEvaluations,
        IPresenceRepository servicePresences,
        IEtablissementRepository serviceEtablissement,
        IAnneeScolaireRepository serviceAnneesScolaires)
    {
        _serviceAffectations = serviceAffectations;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _serviceCreneaux = serviceCreneaux;
        _serviceEvaluations = serviceEvaluations;
        _servicePresences = servicePresences;
        _serviceEtablissement = serviceEtablissement;
        _serviceAnneesScolaires = serviceAnneesScolaires;

        var contexte = ContexteTableauDeBordEnseignant.Prochain;
        ContexteTableauDeBordEnseignant.Prochain = null;

        _enseignant = contexte;
        _enseignantId = contexte?.Id ?? Guid.Empty;
        NomAffiche = contexte?.Nom ?? "Enseignant";

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;

        if (_enseignantId == Guid.Empty || !SessionUtilisateur.EstConnecte)
        {
            EstChargement = false;
            return;
        }

        var ct = CancellationToken.None;
        await ChargerEtablissementAsync(ct);
        var tacheEvaluations = ChargerEvaluationsAsync(ct);
        await ChargerAffectationsClassesEtCreneauxAsync(ct);
        EvaluationsEnBrouillonCount = await tacheEvaluations;
        EstChargement = false;
    }

    /// <summary>Établissement + année scolaire active pour l'eyebrow du
    /// PageHeader — même sélection d'année "active" que
    /// MatieresFicheViewModel.ObtenirAnneeActiveAsync/TableauDeBordViewModel
    /// (bornes DateDebut/DateFin, repli sur la plus récente).</summary>
    private async Task ChargerEtablissementAsync(CancellationToken ct)
    {
        try
        {
            var tacheEtablissement = _serviceEtablissement.ObtenirEtablissementAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            await Task.WhenAll(tacheEtablissement, tacheAnnees);

            var aujourdHui = DateTime.UtcNow.Date;
            var anneeActive = tacheAnnees.Result.FirstOrDefault(a => a.DateDebut.Date <= aujourdHui && aujourdHui <= a.DateFin.Date)
                ?? tacheAnnees.Result.OrderByDescending(a => a.DateDebut).FirstOrDefault();

            EtablissementEtAnneeAffiche = anneeActive is null
                ? tacheEtablissement.Result.Nom
                : $"{tacheEtablissement.Result.Nom} · Année {anneeActive.Libelle}";

            _delaiJustificationJours = tacheEtablissement.Result.DelaiJustificationAbsenceJours;
            TexteDelaiJustification = $"Délai de justification : {_delaiJustificationJours} jours";
        }
        catch (Exception ex)
        {
            EtablissementEtAnneeAffiche = "—";
            ErreurChargement ??= TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    /// <summary>Compte les évaluations en brouillon de cet enseignant —
    /// isolé de <see cref="ChargerAffectationsClassesEtCreneauxAsync"/> pour
    /// qu'une panne réseau sur <see cref="IAffectationEnseignantRepository"/>
    /// (seule dépendance encore HTTP de cet écran, recâblage 2026-09-28) ne
    /// masque pas ce compteur.</summary>
    private async Task<int> ChargerEvaluationsAsync(CancellationToken ct)
    {
        try
        {
            var evaluations = await _serviceEvaluations.ObtenirEvaluationsAsync(ct);
            return evaluations.Count(e => e.EnseignantId == _enseignantId && e.Statut == StatutEvaluationApi.Brouillon);
        }
        catch (Exception ex)
        {
            ErreurChargement ??= TraducteurErreurs.VersMessageHumain(ex);
            return 0;
        }
    }

    private async Task ChargerAffectationsClassesEtCreneauxAsync(CancellationToken ct)
    {
        try
        {
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheCreneaux = _serviceCreneaux.ObtenirCreneauxAsync(null, _enseignantId, ct);
            var tachePresences = _servicePresences.ObtenirPresencesAsync(ct);
            await Task.WhenAll(tacheAffectations, tacheClasses, tacheInscriptions, tacheCreneaux, tachePresences);

            var classesParId = tacheClasses.Result.ToDictionary(c => c.Id);
            _classesParId = classesParId;
            var mesAffectations = tacheAffectations.Result.Where(a => a.EnseignantId == _enseignantId).ToList();

            // Regroupement par ClasseId (pas par affectation) : un enseignant
            // peut avoir plusieurs affectations pour la même classe (ex.
            // professeur principal + 2e matière, ou changement de titulaire —
            // voir ModifierClasseViewModel) sans quoi la classe serait
            // dupliquée dans ClassesResumeAffiche et son effectif compté deux
            // fois dans ElevesSuivisTotal.
            MesClasses.Clear();
            foreach (var groupe in mesAffectations.GroupBy(a => a.ClasseId))
            {
                if (!classesParId.TryGetValue(groupe.Key, out var classe)) continue;

                var anneeScolaireId = groupe.First().AnneeScolaireId;
                var effectif = tacheInscriptions.Result.Count(i =>
                    i.ClasseId == groupe.Key && i.AnneeScolaireId == anneeScolaireId);
                var estProfesseurPrincipal = groupe.Any(a => a.ProfesseurPrincipal);

                MesClasses.Add(new ClasseEnseignantLigne(classe.Id, classe.Nom, classe.Salle, effectif, estProfesseurPrincipal));
            }

            OnPropertyChanged(nameof(ClassesResumeAffiche));
            OnPropertyChanged(nameof(ElevesSuivisTotal));
            OnPropertyChanged(nameof(ElevesSuivisDetailAffiche));

            // "Absences à traiter" (audit équipe pluridisciplinaire,
            // RAPPORT.md) : jusqu'ici Valeur="3"/Delta="3ème A · en attente
            // de justification" figés en XAML, sans aucun rapport avec les
            // présences réelles — même fenêtre de 5 jours que
            // TableauDeBordViewModel/admin (ChargerPresencesAsync), filtrée
            // sur les seules classes de CET enseignant.
            var mesClasseIds = MesClasses.Select(c => c.ClasseId).ToHashSet();
            var fenetreJustification = DateTime.UtcNow.Date.AddDays(-_delaiJustificationJours);
            var absencesParClasse = tachePresences.Result
                .Where(p => mesClasseIds.Contains(p.ClasseId) &&
                            p.Date.Date >= fenetreJustification &&
                            p.Statut != StatutPresenceApi.Present &&
                            (p.JustificationStatut is null || p.JustificationStatut == StatutJustificationApi.EnAttente))
                .GroupBy(p => p.ClasseId)
                .ToDictionary(g => g.Key, g => g.Count());

            var classesConcernees = string.Join(" · ", absencesParClasse.Keys.Select(id => classesParId.GetValueOrDefault(id)?.Nom ?? "—"));

            NombreAbsencesATraiter = absencesParClasse.Values.Sum();
            DetailAbsencesATraiter = NombreAbsencesATraiter == 0
                ? "Aucune absence en attente de justification"
                : $"{classesConcernees} · en attente de justification";
            PhraseAttentionAbsences = NombreAbsencesATraiter == 0
                ? "Aucune absence ni retard en attente de justification."
                : $"{NombreAbsencesATraiter} absence(s) et retard(s) de {classesConcernees} en attente de justification";

            var jourSemaine = DateTime.Now.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)DateTime.Now.DayOfWeek;
            CreneauxAujourdhui.Clear();
            foreach (var creneau in tacheCreneaux.Result.Where(c => c.JourSemaine == jourSemaine && c.EnseignantId == _enseignantId).OrderBy(c => c.HeureDebut))
            {
                if (!classesParId.TryGetValue(creneau.ClasseId, out var classe)) continue;
                CreneauxAujourdhui.Add(new CreneauAujourdhuiLigne(
                    $"{creneau.HeureDebut:hh\\hmm} – {creneau.HeureFin:hh\\hmm}", classe.Nom, creneau.Salle));
            }
            OnPropertyChanged(nameof(CoursAujourdhuiCount));
        }
        catch (Exception ex)
        {
            // MesClasses/CreneauxAujourdhui restent vides plutôt que de
            // bloquer l'affichage du reste de l'écran — les évaluations
            // (seule source hors-ligne de cet écran) sont chargées
            // indépendamment ci-dessus et ne dépendent pas de la
            // disponibilité du réseau.
            DetailAbsencesATraiter = "—";
            ErreurChargement ??= TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Quicklink "Ma fiche enseignant".</summary>
    [RelayCommand]
    private void VoirFicheEnseignant()
    {
        if (_enseignantId == Guid.Empty) return;
        ContexteFicheEnseignant.Prochain = _enseignant;
        NavigationDemandee?.Invoke(this, "enseignants-fiche");
    }

    /// <summary>Bouton "Semaine complète" du panneau emploi du temps.</summary>
    [RelayCommand]
    private void VoirSemaineComplete()
    {
        if (_enseignantId == Guid.Empty) return;
        ContexteEmploiDuTempsEnseignant.Prochain = (_enseignantId, NomAffiche);
        NavigationDemandee?.Invoke(this, "enseignants-emploi-du-temps");
    }

    /// <summary>Carte "Mes classes" (audit équipe pluridisciplinaire,
    /// RAPPORT.md) : jusqu'ici purement visuelle, sans Command — construit
    /// un ClasseCarte à partir des données DÉJÀ chargées de cet écran
    /// (_classesParId, effectif de MesClasses) plutôt que de refaire les
    /// appels Api que ClassesFicheViewModel refera lui-même pour ses propres
    /// listes (Matières/Élèves). Titulaire volontairement laissé absent
    /// (null) : le déduire fidèlement demanderait de charger aussi les
    /// matières pour un simple libellé secondaire de la fiche — mieux une
    /// absence honnête ("Aucun titulaire assigné") qu'une valeur à moitié
    /// reconstruite.</summary>
    [RelayCommand]
    private void VoirClasse(Guid classeId)
    {
        if (!_classesParId.TryGetValue(classeId, out var classe)) return;
        var ligne = MesClasses.FirstOrDefault(c => c.ClasseId == classeId);
        if (ligne is null) return;

        ContexteFicheClasse.Prochain = new ClasseCarte(
            classe.Id, classe.Nom, classe.Cycle, classe.TypeEnseignement, classe.Capacite, classe.Salle,
            classe.NiveauClasseId, classe.AnneeScolaireId,
            titulaireEnseignantId: null, titulaireNom: null, titulaireMatiereId: null, titulaireMatiere: null,
            effectifActuel: ligne.EffectifEleves);
        NavigationDemandee?.Invoke(this, "classes-fiche");
    }

    /// <summary>"Traiter" (absences) et "Registre de présences" (accès
    /// rapides) — même destination, une seule commande partagée.</summary>
    [RelayCommand]
    private void AllerVersPresences() => NavigationDemandee?.Invoke(this, "presences");

    /// <summary>"Saisir" (évaluations en brouillon) et "Saisir mes notes"
    /// (accès rapides) — même destination, une seule commande partagée.</summary>
    [RelayCommand]
    private void AllerVersNotes() => NavigationDemandee?.Invoke(this, "notes");
}
