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
using GenieSoft.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Matieres;

/// <summary>Un enseignant assigné à la matière consultée (carte "Enseignants
/// assignés"), résolu depuis les affectations réelles — regroupées par
/// enseignant, avec la liste de ses classes pour cette matière.</summary>
public sealed record EnseignantAssigneLigne(string Nom, string Initiales, int TeinteIndex, string ClassesAffiche)
{
    public bool EstTeinte0 => TeinteIndex == 0;
    public bool EstTeinte1 => TeinteIndex == 1;
    public bool EstTeinte2 => TeinteIndex == 2;
    public bool EstTeinte3 => TeinteIndex == 3;
}

/// <summary>Un coefficient réel de la matière consultée pour un niveau de
/// classe et une année scolaire donnés (carte "Coefficients par niveau").</summary>
public sealed record CoefficientLigne(string NiveauNom, string AnneeLibelle, string CoefficientAffiche);

/// <summary>
/// Alimente MatieresFicheView : la fiche détail d'une matière.
///
/// Réécrite le 2026-09-20 (recommandation UX/UI validée) : la fiche
/// n'affichait jusqu'ici que des données figées pour "Mathématiques". Elle
/// affiche désormais l'identité réelle transmise via ContexteFicheMatiere
/// (posée par MatieresListeViewModel) et charge de façon asynchrone :
///
/// - "Coefficients par niveau" (NOUVEAU) : les vrais coefficients de cette
///   matière (GET /api/coefficients-matiere), avec un formulaire d'ajout
///   inline (POST) — remplace le badge "Coefficient 4" unique de la
///   maquette, qui ne correspond à aucun champ réel de Matiere (voir le
///   commentaire de tête de MatiereLigne : un coefficient est rattaché à un
///   niveau de classe ET une année scolaire, jamais à la matière seule).
/// - "Enseignants assignés" / "Classes où la matière est enseignée" : réels,
///   résolus depuis les affectations (GET /api/affectations-enseignants).
/// - "Exemple de résultat" de la maquette est retiré : aucune donnée réelle
///   ne peut incarner honnêtement une "note représentative".
/// - "Archiver la matière" (DELETE /api/matieres/{id}) et "Modifier" (PUT)
///   sont désormais réellement fonctionnels.
/// </summary>
public sealed partial class MatieresFicheViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IMatiereRepository _serviceMatieres;
    private readonly ICoefficientMatiereRepository _serviceCoefficients;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IClasseRepository _serviceClasses;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly MatiereLigne? _matiere;

    public string NomAffiche { get; }

    /// <summary>Code brut ("MATH"), pour la ligne "Code" de la carte
    /// "Informations générales" — distinct de <see cref="CodeAffiche"/>
    /// ("Code MATH"), utilisé dans le sous-titre de l'en-tête.</summary>
    public string? Code { get; }

    public string CodeAffiche { get; }
    public string Initiales { get; }
    public int TeinteIndex { get; }
    public bool EstTeinte0 => TeinteIndex == 0;
    public bool EstTeinte1 => TeinteIndex == 1;
    public bool EstTeinte2 => TeinteIndex == 2;
    public bool EstTeinte3 => TeinteIndex == 3;

    /// <summary>Fil d'Ariane (matieres-fiche.html:78-82).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CyclesConfigures))]
    [NotifyPropertyChangedFor(nameof(SousTitreAffiche))]
    public partial string CyclesAffiche { get; set; } = "Non configuré";

    public bool CyclesConfigures => CyclesAffiche != "Non configuré";

    /// <summary>Sous-titre de l'en-tête ("Code MATH · Collège, Lycée") —
    /// combine le code brut et le résumé de cycles calculé.</summary>
    public string SousTitreAffiche => $"{CodeAffiche} · {CyclesAffiche}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoefficientBadgeAffiche))]
    public partial string CoefficientAffiche { get; set; } = "—";

    /// <summary>Badge de l'en-tête ("Coefficient : 1 – 4") — remplace le
    /// badge "Coefficient 4" figé de la maquette d'origine.</summary>
    public string CoefficientBadgeAffiche => $"Coefficient : {CoefficientAffiche}";

    [ObservableProperty]
    public partial int NombreClasses { get; set; }

    [ObservableProperty]
    public partial int NombreEnseignants { get; set; }

    public ObservableCollection<CoefficientLigne> Coefficients { get; } = [];

    public ObservableCollection<EnseignantAssigneLigne> EnseignantsAssignes { get; } = [];

    public ObservableCollection<string> ClassesEnseignees { get; } = [];

    // ---------- Formulaire d'ajout inline "Coefficients par niveau" ----------

    public IReadOnlyList<NiveauClasseApiDto> NiveauxDisponibles { get; private set; } = [];
    public IReadOnlyList<AnneeScolaireApiDto> AnneesDisponibles { get; private set; } = [];

    [ObservableProperty]
    public partial NiveauClasseApiDto? NiveauSelectionne { get; set; }

    [ObservableProperty]
    public partial AnneeScolaireApiDto? AnneeSelectionnee { get; set; }

    [ObservableProperty]
    public partial decimal? CoefficientSaisi { get; set; }

    [ObservableProperty]
    public partial string? ErreurCoefficient { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutCoefficient { get; set; }

    public MatieresFicheViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<ICoefficientMatiereRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<INiveauClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>())
    {
    }

    public MatieresFicheViewModel(
        IMatiereRepository serviceMatieres,
        ICoefficientMatiereRepository serviceCoefficients,
        INiveauClasseRepository serviceNiveauxClasses,
        IAnneeScolaireRepository serviceAnneesScolaires,
        IAffectationEnseignantRepository serviceAffectations,
        IClasseRepository serviceClasses,
        IEnseignantRepository serviceEnseignants)
    {
        _serviceMatieres = serviceMatieres;
        _serviceCoefficients = serviceCoefficients;
        _serviceNiveauxClasses = serviceNiveauxClasses;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceAffectations = serviceAffectations;
        _serviceClasses = serviceClasses;
        _serviceEnseignants = serviceEnseignants;

        _matiere = ContexteFicheMatiere.Prochain;
        ContexteFicheMatiere.Prochain = null;

        NomAffiche = _matiere?.Nom ?? "Mathématiques";
        Code = _matiere?.Code ?? "MATH";
        CodeAffiche = _matiere?.CodeAffiche ?? "Code MATH";
        Initiales = _matiere?.Initiales ?? "MA";
        TeinteIndex = _matiere is not null ? GenieSoft.Client.Utilitaires.TeinteAvatar.IndexPourNom(_matiere.Nom) : 0;

        FilAriane =
        [
            new("Matières", false),
            new(NomAffiche, true),
        ];

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;

        if (_matiere is null || !SessionUtilisateur.EstConnecte)
        {
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheCoefficients = _serviceCoefficients.ObtenirCoefficientsAsync(ct);
            var tacheNiveaux = _serviceNiveauxClasses.ObtenirNiveauxClassesAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            await Task.WhenAll(tacheCoefficients, tacheNiveaux, tacheAnnees, tacheAffectations, tacheClasses, tacheEnseignants);

            NiveauxDisponibles = tacheNiveaux.Result;
            AnneesDisponibles = tacheAnnees.Result;
            OnPropertyChanged(nameof(NiveauxDisponibles));
            OnPropertyChanged(nameof(AnneesDisponibles));
            AnneeSelectionnee = ChoisirAnneeParDefaut(tacheAnnees.Result);

            var niveauxParId = tacheNiveaux.Result.ToDictionary(n => n.Id, n => n.Nom);
            var anneesParId = tacheAnnees.Result.ToDictionary(a => a.Id, a => a.Libelle);
            var classesParId = tacheClasses.Result.ToDictionary(c => c.Id, c => c.Nom);
            var enseignantsParId = tacheEnseignants.Result.ToDictionary(e => e.Id, e => e);

            var coefficientsMatiere = tacheCoefficients.Result.Where(c => c.MatiereId == _matiere.Id).ToList();
            var affectationsMatiere = tacheAffectations.Result.Where(a => a.MatiereId == _matiere.Id).ToList();

            RepeuplerCoefficients(coefficientsMatiere, niveauxParId, anneesParId);

            var cycleParNiveau = tacheNiveaux.Result.ToDictionary(n => n.Id, n => n.Cycle);
            CyclesAffiche = CalculsMatiere.CalculerCyclesAffiche(coefficientsMatiere, cycleParNiveau);
            CoefficientAffiche = CalculsMatiere.CalculerCoefficientAffiche(coefficientsMatiere);

            NombreClasses = affectationsMatiere.Select(a => a.ClasseId).Distinct().Count();
            NombreEnseignants = affectationsMatiere.Select(a => a.EnseignantId).Distinct().Count();

            EnseignantsAssignes.Clear();
            foreach (var groupe in affectationsMatiere.GroupBy(a => a.EnseignantId))
            {
                if (!enseignantsParId.TryGetValue(groupe.Key, out var enseignant)) continue;

                var nom = $"{enseignant.Prenom} {enseignant.Nom}";
                var classes = groupe.Select(a => classesParId.GetValueOrDefault(a.ClasseId, "—")).Distinct();
                EnseignantsAssignes.Add(new EnseignantAssigneLigne(
                    nom,
                    CalculerInitiales(enseignant.Prenom, enseignant.Nom),
                    GenieSoft.Client.Utilitaires.TeinteAvatar.IndexPourNom(nom),
                    string.Join(", ", classes)));
            }

            ClassesEnseignees.Clear();
            foreach (var classeId in affectationsMatiere.Select(a => a.ClasseId).Distinct())
            {
                ClassesEnseignees.Add(classesParId.GetValueOrDefault(classeId, "—"));
            }
        }
        catch (AppelApiEchoueException)
        {
            // Les cartes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste de la fiche (identité déjà connue via
            // ContexteFicheMatiere) — même tolérance qu'EnseignantsFicheViewModel.
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            // Les cartes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste de la fiche (identité déjà connue via
            // ContexteFicheMatiere) — même tolérance qu'EnseignantsFicheViewModel.
        }
        finally
        {
            EstChargement = false;
        }
    }

    private void RepeuplerCoefficients(
        IEnumerable<CoefficientMatiereApiDto> coefficients,
        IReadOnlyDictionary<Guid, string> niveauxParId, IReadOnlyDictionary<Guid, string> anneesParId)
    {
        Coefficients.Clear();
        foreach (var coefficient in coefficients.OrderBy(c => niveauxParId.GetValueOrDefault(c.NiveauClasseId, "—")))
        {
            Coefficients.Add(new CoefficientLigne(
                niveauxParId.GetValueOrDefault(coefficient.NiveauClasseId, "—"),
                anneesParId.GetValueOrDefault(coefficient.AnneeScolaireId, "—"),
                coefficient.Coefficient.ToString("0.##")));
        }
    }

    /// <summary>Choisit l'année scolaire couvrant la date du jour, ou à
    /// défaut la plus récente par date de début — aucun champ "active" côté
    /// Api (AnneeScolaireApiDto ne le porte pas) : simple heuristique de
    /// confort pour présélectionner le formulaire d'ajout, jamais imposée.</summary>
    private static AnneeScolaireApiDto? ChoisirAnneeParDefaut(IReadOnlyList<AnneeScolaireApiDto> annees)
    {
        var aujourdHui = DateTime.Today;
        return annees.FirstOrDefault(a => a.DateDebut <= aujourdHui && aujourdHui <= a.DateFin)
            ?? annees.OrderByDescending(a => a.DateDebut).FirstOrDefault();
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    /// <summary>Formulaire d'ajout inline de la carte "Coefficients par
    /// niveau" : POST /api/coefficients-matiere, sans modale séparée — on
    /// saisit et on valide directement dans la carte.</summary>
    [RelayCommand]
    private async Task AjouterCoefficientAsync()
    {
        if (_matiere is null) return;

        ErreurCoefficient = NiveauSelectionne is null ? "Sélectionnez un niveau."
            : AnneeSelectionnee is null ? "Sélectionnez une année scolaire."
            : CoefficientSaisi is null or <= 0 ? "Le coefficient doit être strictement positif."
            : null;

        if (ErreurCoefficient is not null) return;

        EstEnCoursAjoutCoefficient = true;
        try
        {
            await _serviceCoefficients.CreerCoefficientAsync(
                new CreerCoefficientMatiereApiRequest(_matiere.Id, NiveauSelectionne!.Id, AnneeSelectionnee!.Id, CoefficientSaisi!.Value),
                CancellationToken.None);

            CoefficientSaisi = null;
            await ChargerAsync();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurCoefficient = ex.Message;
        }
        catch (DomainException ex)
        {
            // Corrige un vrai plantage signalé par l'utilisateur (2026-10-01) :
            // ServiceCoefficientsMatiereLocal (implémentation locale SQLite,
            // voir EnregistrementServices) lève DomainException pour un
            // doublon matière/niveau/année, jamais AppelApiEchoueException
            // (réservée à ServiceCoefficientsMatiere, l'implémentation HTTP
            // — plus utilisée ici depuis le passage en local). Sans ce catch,
            // l'exception n'était jamais attrapée.
            ErreurCoefficient = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurCoefficient = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutCoefficient = false;
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void Retour() => NavigationDemandee?.Invoke(this, "matieres");

    /// <summary>"Modifier" (bouton d'en-tête) : même modale que
    /// MatieresListeViewModel.ModifierMatiereCommand. Recharger l'identité
    /// affichée en place n'est pas possible ici (NomAffiche/CodeAffiche sont
    /// en lecture seule, posés une seule fois au constructeur) — même limite
    /// assumée que ClassesFicheViewModel/EnseignantsFicheViewModel.ModifierAsync.</summary>
    [RelayCommand]
    private async Task ModifierAsync()
    {
        if (_matiere is null) return;
        var vm = new ModifierMatiereViewModel(_matiere, _serviceMatieres);
        await ServiceModal.Instance.OuvrirAsync(vm);
    }

    /// <summary>"Archiver la matière" : DELETE /api/matieres/{id}, avec
    /// confirmation. Contrairement à Enseignant.Desactiver (réversible via
    /// "Réactiver"), l'archivage est une suppression logique — la matière
    /// disparaît des listes, donc on revient à la liste après confirmation
    /// plutôt que de rester sur une fiche qui n'existe plus.</summary>
    [RelayCommand]
    private async Task ArchiverAsync()
    {
        if (_matiere is null) return;

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette matière ?",
            $"{NomAffiche} sera archivée et ne sera plus visible dans la liste des matières.",
            ct => _serviceMatieres.ArchiverMatiereAsync(_matiere.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            NavigationDemandee?.Invoke(this, "matieres");
        }
    }
}
