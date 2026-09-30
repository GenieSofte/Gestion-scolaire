using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>
/// Alimente NotesView : les 2 onglets "Saisie des notes" et "Bulletins".
///
/// Réécrit intégralement le 2026-09-20 (recommandation UX/UI validée) : la
/// première transcription n'avait aucun service Api pour ce module —
/// 10 élèves et 3 notes figés, 11 classes de démonstration dans l'onglet
/// Bulletins, aucun bouton fonctionnel. Désormais :
///
/// - "Saisie des notes" : Classe/Matière/Période réels ; les colonnes du
///   tableau sont les vraies évaluations de cette combinaison (plus 3
///   colonnes fixes) — "Ajouter une évaluation" crée une évaluation réelle.
///   La moyenne par élève et le résumé de classe reproduisent exactement la
///   pondération par coefficient d'évaluation du serveur (voir
///   NoteEleveLigne). "Enregistrer les notes" envoie un lot réel
///   (POST /api/notes/lot). Une évaluation se verrouille ("Valider cette
///   évaluation") une fois ses notes saisies : ses cellules deviennent alors
///   réellement en lecture seule (Note.Modifier/CreerNote refusent déjà côté
///   serveur toute écriture sur une évaluation validée) et ses notes
///   entrent dans le calcul officiel des moyennes (seules les évaluations
///   validées y comptent, voir GenererSynthesesPeriodeHandler).
/// - "Bulletins" : classes/effectifs réels, génération réelle
///   (POST /api/syntheses-periode/generer puis POST /api/bulletins/generer,
///   orchestrés en une seule action car GenererBulletins exige des
///   synthèses déjà calculées), statuts réels.
///
/// La Période sélectionnée est PARTAGÉE entre les deux onglets (un seul
/// sélecteur, dans l'onglet Saisie) — l'eyebrow de la maquette d'origine
/// ("Trimestre 1 · 2026-2027") est déjà une valeur unique pour tout l'écran,
/// pas un état indépendant par onglet.
/// </summary>
public partial class NotesViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IClasseRepository _serviceClasses;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IPeriodeNotationRepository _servicePeriodes;
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IEleveRepository _serviceEleves;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly INoteRepository _serviceNotes;
    private readonly ITypeEvaluationRepository _serviceTypesEvaluation;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IBulletinRepository _serviceBulletins;
    private readonly ISynthesePeriodeRepository _serviceSynthesesPeriode;

    private IReadOnlyList<ClasseApiDto> _classes = [];
    private IReadOnlyList<MatiereApiDto> _matieres = [];
    private IReadOnlyList<AffectationEnseignantApiDto> _affectations = [];
    private IReadOnlyList<TypeEvaluationApiDto> _typesEvaluation = [];
    private IReadOnlyList<EnseignantApiDto> _enseignants = [];
    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private Guid? _enseignantResolu;

    // ---------- Référentiels (chargés une fois, au démarrage) ----------

    public ObservableCollection<ClasseApiDto> ClassesDisponibles { get; } = [];
    public ObservableCollection<MatiereApiDto> MatieresDisponibles { get; } = [];
    public ObservableCollection<PeriodeNotationApiDto> PeriodesDisponibles { get; } = [];

    [ObservableProperty]
    public partial bool EstChargementReferentiels { get; set; } = true;

    [ObservableProperty]
    public partial string? ErreurReferentiels { get; set; }

    // ---------- Onglet "Saisie des notes" ----------

    [ObservableProperty]
    public partial ClasseApiDto? ClasseSelectionnee { get; set; }

    [ObservableProperty]
    public partial MatiereApiDto? MatiereSelectionnee { get; set; }

    [ObservableProperty]
    public partial PeriodeNotationApiDto? PeriodeSelectionnee { get; set; }

    partial void OnClasseSelectionneeChanged(ClasseApiDto? value)
    {
        MettreAJourMatieresDisponibles();
        _ = ChargerGrilleAsync();
        _ = ChargerBulletinsAsync();
    }

    partial void OnMatiereSelectionneeChanged(MatiereApiDto? value) => _ = ChargerGrilleAsync();

    partial void OnPeriodeSelectionneeChanged(PeriodeNotationApiDto? value)
    {
        _ = ChargerGrilleAsync();
        _ = ChargerBulletinsAsync();
    }

    [ObservableProperty]
    public partial bool EstChargementGrille { get; set; }

    [ObservableProperty]
    public partial string? ErreurGrille { get; set; }

    [ObservableProperty]
    public partial string TitreCarte { get; set; } = "Sélectionnez une classe, une matière et une période";

    [ObservableProperty]
    public partial bool PeutAjouterEvaluation { get; set; }

    public ObservableCollection<EvaluationColonneLigne> Colonnes { get; } = [];
    public ObservableCollection<NoteEleveLigne> Lignes { get; } = [];

    [ObservableProperty]
    public partial string TexteAffichageGrille { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MoyenneAffichee { get; set; } = "— / 20";

    [ObservableProperty]
    public partial string NoteMaxAffichee { get; set; } = "— / 20";

    [ObservableProperty]
    public partial string NoteMinAffichee { get; set; } = "— / 20";

    [ObservableProperty]
    public partial bool EstEnCoursEnregistrement { get; set; }

    [ObservableProperty]
    public partial string StatutEnregistrement { get; set; } = string.Empty;

    // ---------- Onglet "Bulletins" ----------

    public ObservableCollection<ClasseBulletinLigne> LignesBulletins { get; } = [];

    [ObservableProperty]
    public partial string StatBulletinsGeneres { get; set; } = "—";

    [ObservableProperty]
    public partial string StatClassesPubliees { get; set; } = "—";

    [ObservableProperty]
    public partial bool EstChargementBulletins { get; set; }

    [ObservableProperty]
    public partial string? ErreurBulletins { get; set; }

    /// <summary>ServiceAffectationsEnseignants/ServiceBulletins/ServiceSynthesesPeriode
    /// restent en ligne (HTTP) : pas encore d'équivalent SQLite local pour ces trois
    /// domaines — écart connu (voir la même remarque sur FinancesViewModel).</summary>
    public NotesViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeNotationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEvaluationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<INoteRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<ITypeEvaluationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IBulletinRepository>(), new ServiceSynthesesPeriode())
    {
    }

    public NotesViewModel(
        IClasseRepository serviceClasses, IMatiereRepository serviceMatieres, IPeriodeNotationRepository servicePeriodes,
        IAffectationEnseignantRepository serviceAffectations, IInscriptionRepository serviceInscriptions, IEleveRepository serviceEleves,
        IEvaluationRepository serviceEvaluations, INoteRepository serviceNotes, ITypeEvaluationRepository serviceTypesEvaluation,
        IEnseignantRepository serviceEnseignants, IBulletinRepository serviceBulletins, ISynthesePeriodeRepository serviceSynthesesPeriode)
    {
        _serviceClasses = serviceClasses;
        _serviceMatieres = serviceMatieres;
        _servicePeriodes = servicePeriodes;
        _serviceAffectations = serviceAffectations;
        _serviceInscriptions = serviceInscriptions;
        _serviceEleves = serviceEleves;
        _serviceEvaluations = serviceEvaluations;
        _serviceNotes = serviceNotes;
        _serviceTypesEvaluation = serviceTypesEvaluation;
        _serviceEnseignants = serviceEnseignants;
        _serviceBulletins = serviceBulletins;
        _serviceSynthesesPeriode = serviceSynthesesPeriode;

        _ = ChargerReferentielsAsync();
    }

    private async Task ChargerReferentielsAsync()
    {
        EstChargementReferentiels = true;
        ErreurReferentiels = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurReferentiels = "Vous devez être connecté pour consulter les notes.";
            EstChargementReferentiels = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tachePeriodes = _servicePeriodes.ObtenirPeriodesNotationAsync(ct);
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheTypes = _serviceTypesEvaluation.ObtenirTypesEvaluationAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            await Task.WhenAll(tacheClasses, tacheMatieres, tachePeriodes, tacheAffectations, tacheTypes, tacheEnseignants, tacheEleves, tacheInscriptions);

            _classes = tacheClasses.Result;
            _matieres = tacheMatieres.Result;
            _affectations = tacheAffectations.Result;
            _typesEvaluation = tacheTypes.Result;
            _enseignants = tacheEnseignants.Result;
            _eleves = tacheEleves.Result;
            _inscriptions = tacheInscriptions.Result;

            ClassesDisponibles.Clear();
            foreach (var classe in _classes.OrderBy(c => c.Nom, StringComparer.OrdinalIgnoreCase))
                ClassesDisponibles.Add(classe);

            PeriodesDisponibles.Clear();
            foreach (var periode in tachePeriodes.Result.OrderBy(p => p.DateDebut))
                PeriodesDisponibles.Add(periode);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurReferentiels = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurReferentiels = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargementReferentiels = false;
        }
    }

    private void MettreAJourMatieresDisponibles()
    {
        MatieresDisponibles.Clear();
        if (ClasseSelectionnee is null) return;

        var idsMatieres = _affectations
            .Where(a => a.ClasseId == ClasseSelectionnee.Id && a.AnneeScolaireId == ClasseSelectionnee.AnneeScolaireId)
            .Select(a => a.MatiereId)
            .Distinct()
            .ToHashSet();

        foreach (var matiere in _matieres.Where(m => idsMatieres.Contains(m.Id)).OrderBy(m => m.Nom, StringComparer.OrdinalIgnoreCase))
            MatieresDisponibles.Add(matiere);

        if (MatiereSelectionnee is not null && !idsMatieres.Contains(MatiereSelectionnee.Id))
            MatiereSelectionnee = null;
    }

    private async Task ChargerGrilleAsync()
    {
        Colonnes.Clear();
        Lignes.Clear();
        PeutAjouterEvaluation = false;
        ErreurGrille = null;

        if (ClasseSelectionnee is null || MatiereSelectionnee is null || PeriodeSelectionnee is null)
        {
            TitreCarte = "Sélectionnez une classe, une matière et une période";
            TexteAffichageGrille = string.Empty;
            RecalculerResume();
            return;
        }

        var affectation = _affectations.FirstOrDefault(a =>
            a.ClasseId == ClasseSelectionnee.Id && a.MatiereId == MatiereSelectionnee.Id && a.AnneeScolaireId == ClasseSelectionnee.AnneeScolaireId);
        _enseignantResolu = affectation?.EnseignantId;
        var nomEnseignant = _enseignantResolu is { } idEns
            ? _enseignants.Where(e => e.Id == idEns).Select(e => $"{e.Prenom} {e.Nom}").FirstOrDefault()
            : null;

        TitreCarte = nomEnseignant is not null
            ? $"{ClasseSelectionnee.Nom} · {MatiereSelectionnee.Nom} · {nomEnseignant}"
            : $"{ClasseSelectionnee.Nom} · {MatiereSelectionnee.Nom}";

        if (_enseignantResolu is null)
        {
            ErreurGrille = "Aucun enseignant n'est assigné à cette matière pour cette classe — impossible d'ajouter une évaluation ou de saisir des notes.";
            RecalculerResume();
            return;
        }

        PeutAjouterEvaluation = true;
        EstChargementGrille = true;

        try
        {
            var ct = CancellationToken.None;
            var tacheEvaluations = _serviceEvaluations.ObtenirEvaluationsAsync(ct);
            var tacheNotes = _serviceNotes.ObtenirNotesAsync(ct);
            await Task.WhenAll(tacheEvaluations, tacheNotes);

            var evaluations = tacheEvaluations.Result
                .Where(e => e.ClasseId == ClasseSelectionnee.Id && e.MatiereId == MatiereSelectionnee.Id && e.PeriodeId == PeriodeSelectionnee.Id)
                .OrderBy(e => e.DateEvaluation)
                .ToList();

            foreach (var evaluation in evaluations)
            {
                Colonnes.Add(new EvaluationColonneLigne(
                    evaluation.Id, evaluation.Nom, evaluation.Coefficient ?? 1m, evaluation.NoteMaximale ?? 20m,
                    evaluation.Statut == StatutEvaluationApi.Validee));
            }

            var notesParEvaluationEtEleve = tacheNotes.Result.ToDictionary(n => (n.EvaluationId, n.EleveId));

            var roster = _inscriptions
                .Where(i => i.ClasseId == ClasseSelectionnee.Id)
                .Select(i => i.EleveId)
                .Distinct()
                .Join(_eleves, id => id, e => e.Id, (_, eleve) => eleve)
                .OrderBy(e => e.Nom, StringComparer.OrdinalIgnoreCase)
                .ThenBy(e => e.Prenom, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var eleve in roster)
            {
                var cellules = evaluations.Select(evaluation =>
                {
                    notesParEvaluationEtEleve.TryGetValue((evaluation.Id, eleve.Id), out var note);
                    return new NoteCelluleLigne(
                        evaluation.Id, eleve.Id, evaluation.Coefficient ?? 1m, evaluation.NoteMaximale ?? 20m,
                        evaluation.Statut == StatutEvaluationApi.Validee, note?.Valeur, note?.Absent ?? false);
                });

                var ligne = new NoteEleveLigne(eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom), eleve.NumeroMatricule, cellules);
                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(NoteEleveLigne.MoyenneValeur)) RecalculerResume();
                };
                Lignes.Add(ligne);
            }

            TexteAffichageGrille = roster.Count switch
            {
                0 => "Aucun élève inscrit dans cette classe.",
                1 => "1 élève",
                _ => $"{roster.Count} élèves",
            };
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurGrille = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurGrille = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargementGrille = false;
            RecalculerResume();
        }
    }

    private void RecalculerResume()
    {
        var moyennes = Lignes.Select(l => l.MoyenneValeur).Where(m => m is not null).Select(m => m!.Value).ToList();

        if (moyennes.Count == 0)
        {
            MoyenneAffichee = "— / 20";
            NoteMaxAffichee = "— / 20";
            NoteMinAffichee = "— / 20";
            return;
        }

        MoyenneAffichee = $"{FormaterUneDecimale(moyennes.Average())} / 20";
        NoteMaxAffichee = $"{FormaterSansZeroFinal(moyennes.Max())} / 20";
        NoteMinAffichee = $"{FormaterSansZeroFinal(moyennes.Min())} / 20";
    }

    private static string FormaterUneDecimale(decimal valeur) => valeur.ToString("F1", CultureInfo.InvariantCulture).Replace('.', ',');

    private static string FormaterSansZeroFinal(decimal valeur) =>
        (valeur % 1 == 0 ? valeur.ToString("F0", CultureInfo.InvariantCulture) : valeur.ToString("F1", CultureInfo.InvariantCulture)).Replace('.', ',');

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    /// <summary>"Ajouter une évaluation" : ouvre la modale de création, recharge la grille si créée.</summary>
    [RelayCommand]
    private async Task AjouterEvaluationAsync()
    {
        if (ClasseSelectionnee is null || MatiereSelectionnee is null || PeriodeSelectionnee is null || _enseignantResolu is null) return;

        var vm = new NouvelleEvaluationViewModel(
            PeriodeSelectionnee.Id, ClasseSelectionnee.Id, MatiereSelectionnee.Id, _enseignantResolu.Value, _typesEvaluation, _serviceEvaluations);
        var cree = await ServiceModal.Instance.OuvrirAsync(vm);
        if (cree == true)
        {
            await ChargerGrilleAsync();
        }
    }

    /// <summary>"Valider cette évaluation" (icône de verrou de chaque
    /// en-tête de colonne) : verrouille définitivement ses notes — elles
    /// entrent alors dans le calcul officiel des moyennes.</summary>
    [RelayCommand]
    private async Task VerrouillerEvaluationAsync(EvaluationColonneLigne colonne)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Verrouiller cette évaluation ?",
            $"« {colonne.Nom} » ne pourra plus être modifiée et ses notes compteront dans les moyennes officielles.",
            async ct =>
            {
                await _serviceEvaluations.SoumettreEvaluationAsync(colonne.Id, ct);
                await _serviceEvaluations.ValiderEvaluationAsync(colonne.Id, ct);
            },
            texteConfirmer: "Verrouiller",
            destructif: true);

        if (confirme)
        {
            await ChargerGrilleAsync();
        }
    }

    /// <summary>"Enregistrer les notes" : envoie en un seul lot toutes les
    /// cellules des évaluations non verrouillées.</summary>
    [RelayCommand]
    private async Task EnregistrerNotesAsync()
    {
        var items = Lignes
            .SelectMany(l => l.Cellules)
            .Where(c => !c.EstVerrouillee)
            .Select(c => new NoteLotItemApiRequest(c.EvaluationId, c.EleveId, c.Valeur, c.EstAbsent))
            .ToList();

        if (items.Count == 0)
        {
            StatutEnregistrement = "Aucune évaluation modifiable à enregistrer.";
            return;
        }

        EstEnCoursEnregistrement = true;
        StatutEnregistrement = "Enregistrement…";
        try
        {
            await _serviceNotes.EnregistrerNotesLotAsync(items, CancellationToken.None);
            StatutEnregistrement = "Notes enregistrées avec succès.";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutEnregistrement = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutEnregistrement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursEnregistrement = false;
        }
    }

    // ---------- Onglet "Bulletins" ----------

    private async Task ChargerBulletinsAsync()
    {
        LignesBulletins.Clear();
        ErreurBulletins = null;

        if (PeriodeSelectionnee is null || _classes.Count == 0)
        {
            StatBulletinsGeneres = "—";
            StatClassesPubliees = "—";
            return;
        }

        EstChargementBulletins = true;
        try
        {
            var bulletins = await _serviceBulletins.ObtenirBulletinsAsync(null, PeriodeSelectionnee.Id, null, CancellationToken.None);
            var bulletinsParClasse = bulletins.GroupBy(b => b.ClasseId).ToDictionary(g => g.Key, g => g.ToList());
            var inscriptionsParClasse = _inscriptions.Where(i => i.AnneeScolaireId == PeriodeSelectionnee.AnneeScolaireId)
                .GroupBy(i => i.ClasseId).ToDictionary(g => g.Key, g => g.Select(i => i.EleveId).Distinct().Count());

            foreach (var classe in _classes.OrderBy(c => c.Nom, StringComparer.OrdinalIgnoreCase))
            {
                var effectif = inscriptionsParClasse.GetValueOrDefault(classe.Id, 0);
                var bulletinsClasse = bulletinsParClasse.GetValueOrDefault(classe.Id, []);
                var moyenneClasse = bulletinsClasse
                    .Select(b => b.Synthese?.MoyenneClasse)
                    .FirstOrDefault(m => m.HasValue);

                var statut = bulletinsClasse.Count == 0
                    ? "Non généré"
                    : bulletinsClasse.All(b => b.Statut == StatutBulletinApi.Publie) ? "Publiés"
                    : bulletinsClasse.Any(b => b.Statut == StatutBulletinApi.Publie) ? "Partiellement publiés"
                    : "Générés";

                LignesBulletins.Add(new ClasseBulletinLigne(
                    classe.Id, classe.Nom, effectif, bulletinsClasse.Count,
                    moyenneClasse is { } m ? FormaterUneDecimale(m) : "—", statut));
            }

            var totalBulletins = bulletins.Count;
            var totalEleves = inscriptionsParClasse.Values.Sum();
            StatBulletinsGeneres = $"{totalBulletins} / {totalEleves}";

            var classesAvecBulletins = bulletinsParClasse.Count;
            StatClassesPubliees = $"{bulletinsParClasse.Count(kv => kv.Value.All(b => b.Statut == StatutBulletinApi.Publie))} / {_classes.Count}";
            _ = classesAvecBulletins;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurBulletins = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurBulletins = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargementBulletins = false;
        }
    }

    /// <summary>"Générer"/"Régénérer" (tableau "Génération par classe") :
    /// régénère d'abord les synthèses de période puis les bulletins — les
    /// deux étapes sont un préalable technique l'une de l'autre côté serveur
    /// (GenererBulletinsHandler refuse sans synthèses existantes), l'écran
    /// les présente comme une seule action.</summary>
    [RelayCommand]
    private async Task GenererPourClasseAsync(ClasseBulletinLigne ligne)
    {
        if (PeriodeSelectionnee is null) return;

        ErreurBulletins = null;
        EstChargementBulletins = true;
        try
        {
            var ct = CancellationToken.None;
            await _serviceSynthesesPeriode.GenererSynthesesAsync(ligne.ClasseId, PeriodeSelectionnee.Id, ct);
            await _serviceBulletins.GenererBulletinsAsync(ligne.ClasseId, PeriodeSelectionnee.Id, ct);
            await ChargerBulletinsAsync();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurBulletins = ex.Message;
            EstChargementBulletins = false;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurBulletins = TraducteurErreurs.VersMessageHumain(ex);
            EstChargementBulletins = false;
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>"Voir" (menu de chaque ligne du tableau "Génération par
    /// classe") : ouvre la liste des élèves de la classe et leur bulletin.</summary>
    [RelayCommand]
    private async Task VoirBulletinsClasseAsync(ClasseBulletinLigne ligne)
    {
        if (PeriodeSelectionnee is null) return;

        try
        {
            var bulletins = await _serviceBulletins.ObtenirBulletinsAsync(ligne.ClasseId, PeriodeSelectionnee.Id, null, CancellationToken.None);
            var elevesParId = _eleves.ToDictionary(e => e.Id);
            var vm = new ClasseBulletinsApercuViewModel(ligne.Classe, bulletins, elevesParId);
            var resultat = await ServiceModal.Instance.OuvrirAsync(vm);
            if (resultat is { } cible)
            {
                ContexteBulletin.Prochain = cible;
                NavigationDemandee?.Invoke(this, "bulletin");
            }
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurBulletins = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurBulletins = TraducteurErreurs.VersMessageHumain(ex);
        }
    }
}
