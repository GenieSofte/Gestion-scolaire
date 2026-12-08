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
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Examens;

/// <summary>
/// Alimente ExamensView : un onglet par type d'examen national réellement en
/// usage dans l'établissement. Rebranché intégralement le 2026-09-21
/// (recommandation UX/UI validée) — la première transcription n'avait aucun
/// service Api (4+2 candidats figés, stepper toujours dans le même état, tous
/// les boutons inertes ou IsEnabled="False"). Étendu le 2026-10-06 (audit
/// §59) : BEPC et Baccalauréat (enseignement général) restent toujours
/// visibles ; les examens professionnels (CAP, BEP, Bac Pro, BTS) n'affichent
/// un onglet que si l'établissement a réellement associé au moins un niveau
/// à ce type d'examen (Paramètres → Académique) ou possède déjà une session
/// de ce type — pas de 4 onglets vides pour les écoles purement générales.
///
/// Chaque onglet est un <see cref="SessionExamenPanneauViewModel"/>
/// indépendant qui cherche sa propre session pour l'année scolaire active,
/// avec UNE liste de classes déjà bornée au niveau associé à son type
/// d'examen (voir <see cref="FiltrerClassesEligibles"/>) — plus de liste
/// complète de toutes les classes de l'année proposée indifféremment pour
/// BEPC et Bac.
///
/// Les deux commandes de résultat (MarquerAdmis/MarquerAjourne) vivent ici,
/// au niveau racine, pas sur chaque panneau : CandidatExamenLigne porte
/// désormais son SessionId, ce qui permet à ExamensView de partager un seul
/// DataTemplate de ligne entre tous les onglets (même patron de résolution
/// que NotesView pour ses commandes de tableau, $parent[UserControl]).
/// </summary>
public partial class ExamensViewModel : ViewModelBase, IDemandeNavigation
{
    private static readonly IReadOnlyList<TypeExamenApi> TypesGeneralToujoursVisibles = [TypeExamenApi.Bepc, TypeExamenApi.Baccalaureat];
    private static readonly IReadOnlyList<TypeExamenApi> TypesProfessionnelsConditionnels = [TypeExamenApi.Cap, TypeExamenApi.Bep, TypeExamenApi.BacPro, TypeExamenApi.Bts];

    private readonly IAnneeScolaireRepository _serviceAnnees;
    private readonly IClasseRepository _serviceClasses;
    private readonly IEleveRepository _serviceEleves;
    private readonly ISessionExamenRepository _serviceSessions;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;

    private Dictionary<Guid, EleveApiDto> _elevesParId = [];
    private Dictionary<Guid, ClasseApiDto> _classesParId = [];
    private readonly Dictionary<TypeExamenApi, SessionExamenPanneauViewModel> _panneauxParType = [];

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial string? Erreur { get; set; }

    [ObservableProperty]
    public partial string TexteSessionsActives { get; set; } = "Chargement…";

    public ObservableCollection<SessionExamenPanneauViewModel> Panneaux { get; } = [];

    public ExamensViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<ISessionExamenRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<INiveauClasseRepository>())
    {
    }

    public ExamensViewModel(
        IAnneeScolaireRepository serviceAnnees, IClasseRepository serviceClasses,
        IEleveRepository serviceEleves, ISessionExamenRepository serviceSessions, INiveauClasseRepository serviceNiveauxClasses)
    {
        _serviceAnnees = serviceAnnees;
        _serviceClasses = serviceClasses;
        _serviceEleves = serviceEleves;
        _serviceSessions = serviceSessions;
        _serviceNiveauxClasses = serviceNiveauxClasses;

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        Erreur = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            Erreur = "Vous devez être connecté pour consulter les examens.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheAnnees = _serviceAnnees.ObtenirAnneesScolairesAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheSessions = _serviceSessions.ObtenirSessionsExamenAsync(ct);
            var tacheNiveaux = _serviceNiveauxClasses.ObtenirNiveauxClassesAsync(ct);
            await Task.WhenAll(tacheAnnees, tacheClasses, tacheEleves, tacheSessions, tacheNiveaux);

            _elevesParId = tacheEleves.Result.ToDictionary(e => e.Id);
            _classesParId = tacheClasses.Result.ToDictionary(c => c.Id);
            var niveauxParId = tacheNiveaux.Result.ToDictionary(n => n.Id);

            var anneeActive = AnneeActive.Pour(tacheAnnees.Result, DateTime.Today); // Travail 24c : l'année de la barre latérale
            if (anneeActive is null)
            {
                Erreur = "Aucune année scolaire n'est configurée.";
                return;
            }

            var classesAnnee = tacheClasses.Result.Where(c => c.AnneeScolaireId == anneeActive.Id).ToList();
            var sessions = tacheSessions.Result;

            // Travail 8 : une école générale ne voit pas les examens professionnels, et inversement.
            var profil = await ProfilEnseignement.LireAsync();
            var typesVisibles = TypesGeneralToujoursVisibles.Where(_ => ProfilEnseignement.Concerne(profil, TypeEnseignementApi.General))
                .Concat(TypesProfessionnelsConditionnels.Where(type => ProfilEnseignement.Concerne(profil, TypeEnseignementApi.Professionnel)
                    && (profil == TypeEnseignementApi.Professionnel
                        || niveauxParId.Values.Any(n => n.TypeExamenAssocie == type) || sessions.Any(s => s.Type == type))))
                .ToList();

            SynchroniserPanneaux(typesVisibles);

            var taches = Panneaux.Select(panneau =>
            {
                var classesEligibles = FiltrerClassesEligibles(classesAnnee, niveauxParId, panneau.Type);
                return panneau.ChargerAsync(anneeActive.Id, anneeActive.Libelle, classesEligibles, sessions, ct);
            });
            await Task.WhenAll(taches);

            var nbActives = Panneaux.Count(p => p.Session is not null);
            TexteSessionsActives = nbActives switch
            {
                0 => "Aucune session",
                1 => "1 session en cours",
                _ => $"{nbActives} sessions en cours",
            };
        }
        catch (AppelApiEchoueException ex)
        {
            Erreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            Erreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <summary>Seules les classes dont le niveau est associé à CE type
    /// d'examen précis sont éligibles — plus aucune classe professionnelle
    /// ne peut être cochée pour BEPC/Bac, ni l'inverse (voir
    /// CreerSessionExamenHandler côté serveur, qui revérifie la même règle).</summary>
    private static IReadOnlyList<ClasseApiDto> FiltrerClassesEligibles(
        IReadOnlyList<ClasseApiDto> classesAnnee, IReadOnlyDictionary<Guid, NiveauClasseApiDto> niveauxParId, TypeExamenApi type) =>
        classesAnnee
            .Where(c => niveauxParId.TryGetValue(c.NiveauClasseId, out var niveau) && niveau.TypeExamenAssocie == type)
            .ToList();

    /// <summary>Crée les panneaux manquants, retire ceux qui ne sont plus
    /// visibles (un niveau professionnel désassocié entre deux visites de
    /// l'écran) — préserve l'identité des panneaux déjà existants pour ne
    /// pas perdre leur état (page, recherche, filtre) à chaque rechargement.</summary>
    private void SynchroniserPanneaux(IReadOnlyList<TypeExamenApi> typesVisibles)
    {
        foreach (var type in _panneauxParType.Keys.Except(typesVisibles).ToList())
        {
            _panneauxParType.Remove(type);
        }

        foreach (var type in typesVisibles)
        {
            if (!_panneauxParType.ContainsKey(type))
            {
                _panneauxParType[type] = new SessionExamenPanneauViewModel(
                    type, LibellesTypeExamen.Pour(type), _serviceSessions, () => _elevesParId, () => _classesParId);
            }
        }

        Panneaux.Clear();
        foreach (var type in typesVisibles)
        {
            Panneaux.Add(_panneauxParType[type]);
        }
    }

    /// <summary>Bouton "Admis(e)" d'une ligne — le panneau propriétaire est
    /// résolu par SessionId (partagé entre tous les onglets, voir le
    /// commentaire de tête).</summary>
    [RelayCommand]
    private Task MarquerAdmisAsync(CandidatExamenLigne ligne) => ResoudrePanneau(ligne)?.DefinirResultatAsync(ligne, ResultatExamenApi.Admis) ?? Task.CompletedTask;

    /// <summary>Bouton "Ajourné(e)" d'une ligne.</summary>
    [RelayCommand]
    private Task MarquerAjourneAsync(CandidatExamenLigne ligne) => ResoudrePanneau(ligne)?.DefinirResultatAsync(ligne, ResultatExamenApi.Ajourne) ?? Task.CompletedTask;

    private SessionExamenPanneauViewModel? ResoudrePanneau(CandidatExamenLigne ligne) =>
        Panneaux.FirstOrDefault(p => p.Session?.Id == ligne.SessionId);

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Lien "Voir Statistiques" de chaque onglet — navigation réelle
    /// (même mécanisme que NotesViewModel.VoirBulletinsClasseAsync).</summary>
    [RelayCommand]
    private void VoirStatistiques() => NavigationDemandee?.Invoke(this, "statistiques");
}
