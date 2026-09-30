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
/// l'identité et les classes viennent désormais de
/// ContexteTableauDeBordEnseignant.Prochain ; à défaut, repli sur
/// l'enseignante de démonstration Zeinabou Moussa (même repli
/// qu'EnseignantsFicheViewModel). La carte "Absences à traiter" reste
/// volontairement non câblée (décision de portée actée, voir la spec) ;
/// l'eyebrow établissement/année et le sous-titre "Aujourd'hui · lundi"
/// restent des littéraux XAML (aucun précédent dynamique dans ce client).
/// </summary>
public sealed partial class TableauDeBordEnseignantViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly EnseignantLigne? _enseignant;
    private readonly Guid _enseignantId;

    public string NomAffiche { get; }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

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
               ConteneurApplication.Fournisseur.GetRequiredService<IEvaluationRepository>())
    {
    }

    public TableauDeBordEnseignantViewModel(
        IAffectationEnseignantRepository serviceAffectations,
        IClasseRepository serviceClasses,
        IInscriptionRepository serviceInscriptions,
        ICreneauEdtRepository serviceCreneaux,
        IEvaluationRepository serviceEvaluations)
    {
        _serviceAffectations = serviceAffectations;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _serviceCreneaux = serviceCreneaux;
        _serviceEvaluations = serviceEvaluations;

        var contexte = ContexteTableauDeBordEnseignant.Prochain;
        ContexteTableauDeBordEnseignant.Prochain = null;

        _enseignant = contexte;
        _enseignantId = contexte?.Id ?? Guid.Empty;
        NomAffiche = contexte?.Nom ?? "Zeinabou Moussa";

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
        var tacheEvaluations = ChargerEvaluationsAsync(ct);
        await ChargerAffectationsClassesEtCreneauxAsync(ct);
        EvaluationsEnBrouillonCount = await tacheEvaluations;
        EstChargement = false;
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
        catch (AppelApiEchoueException)
        {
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
            await Task.WhenAll(tacheAffectations, tacheClasses, tacheInscriptions, tacheCreneaux);

            var classesParId = tacheClasses.Result.ToDictionary(c => c.Id);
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
        catch (Exception ex) when (ex is AppelApiEchoueException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            // MesClasses/CreneauxAujourdhui restent vides plutôt que de
            // bloquer l'affichage du reste de l'écran — les évaluations
            // (seule source hors-ligne de cet écran) sont chargées
            // indépendamment ci-dessus et ne dépendent pas de la
            // disponibilité du réseau.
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
}
