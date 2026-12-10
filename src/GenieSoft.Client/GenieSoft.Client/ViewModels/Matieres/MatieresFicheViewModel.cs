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
///
/// Revue d'équipe du 2026-10-05 (RAPPORT.md §54), complétée depuis : "Modifier"
/// affiche un retour (<see cref="MessageConfirmation"/>) ET réapplique
/// NomAffiche/Code/CodeAffiche/Initiales en place après un enregistrement
/// réussi (voir ModifierAsync) — même patron que BasculerActifAsync sur les
/// fiches Élève/Enseignant. La revue du 2026-10-05 n'avait posé que le
/// message, avec un aveu explicite ("retournez à la liste pour voir les
/// changements") — devenu inutile maintenant que la fiche se met à jour
/// elle-même.
/// - "Alertes" (<see cref="Alertes"/>) n'est plus la carte figée "Aucune
///   alerte" recopiée sur Classes/Enseignants/Élèves : elle détecte un vrai
///   risque calculable depuis les données déjà chargées — une classe où
///   cette matière est enseignée (affectation réelle) sans aucun coefficient
///   configuré pour son (niveau, année), ce qui l'exclurait silencieusement
///   du calcul des moyennes de cette classe.
/// - Le formulaire d'ajout "Coefficients par niveau" valide désormais en
///   vivant (bornes alignées sur <c>Garde.Montant(coefficient, 5, 2, ...)</c>
///   = 999,99 maximum) et détecte un doublon avant même l'envoi, au lieu
///   d'attendre l'exception serveur/domaine.
/// </summary>
public sealed partial class MatieresFicheViewModel : ViewModelBase, IDemandeNavigation
{
    // Actions affichées selon les droits (2026-10-30), mêmes droits que les services locaux.
    public bool PeutModifier { get; } = GardeDroits.Autorise(CodesPermission.MatiereModifier);
    public bool PeutArchiver { get; } = GardeDroits.Autorise(CodesPermission.MatiereArchiver);
    public bool PeutAjouterCoefficient { get; } = GardeDroits.Autorise(CodesPermission.CoefficientMatiereCreer);

    private readonly IMatiereRepository _serviceMatieres;
    private readonly ICoefficientMatiereRepository _serviceCoefficients;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IClasseRepository _serviceClasses;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly MatiereLigne? _matiere;

    [ObservableProperty]
    public partial string NomAffiche { get; set; }

    /// <summary>Code brut ("MATH"), pour la ligne "Code" de la carte
    /// "Informations générales" — distinct de <see cref="CodeAffiche"/>
    /// ("Code MATH"), utilisé dans le sous-titre de l'en-tête.</summary>
    [ObservableProperty]
    public partial string? Code { get; set; }

    [ObservableProperty]
    public partial string CodeAffiche { get; set; }

    [ObservableProperty]
    public partial string Initiales { get; set; }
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

    /// <summary>Alertes réelles calculées (2026-10-05, §54) — voir le
    /// commentaire de tête de la classe.</summary>
    public ObservableCollection<string> Alertes { get; } = [];

    /// <summary>Confirmation après "Modifier" (2026-10-05, §54) — même
    /// mécanisme et même limite assumée que ClassesFicheViewModel
    /// (NomAffiche/Code ne peuvent pas être rafraîchis en place ici).</summary>
    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    /// <summary>Point 10.1 de l'audit (2026-10-19, mécanisme transverse Archiver/Réactiver) —
    /// jusqu'ici aucune réactivation n'existait pour Matière (voir ReactiverAsync ci-dessous).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstActive))]
    [NotifyPropertyChangedFor(nameof(EstArchivee))]
    public partial bool EstSupprime { get; set; }

    public bool EstActive => !EstSupprime;
    public bool EstArchivee => EstSupprime;

    /// <summary>Copie brute des coefficients déjà configurés pour cette
    /// matière (toutes années/niveaux confondus), posée par
    /// <see cref="ChargerAsync"/> — utilisée pour détecter un doublon
    /// (niveau, année) côté client, avant même l'envoi.</summary>
    private IReadOnlyList<CoefficientMatiereApiDto> _coefficientsActuels = [];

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

    partial void OnNiveauSelectionneChanged(NiveauClasseApiDto? value) => ValiderCoefficientInline();
    partial void OnAnneeSelectionneeChanged(AnneeScolaireApiDto? value) => ValiderCoefficientInline();
    partial void OnCoefficientSaisiChanged(decimal? value) => ValiderCoefficientInline();

    /// <summary>Validation vivante du formulaire d'ajout inline (2026-10-05,
    /// §54) : auparavant calculée seulement au clic "+". Bornes alignées sur
    /// le domaine (<c>CoefficientMatiere</c> : <c>Garde.Montant(coefficient,
    /// 5, 2, ...)</c> = 999,99 maximum) et détection de doublon (niveau,
    /// année) contre <see cref="_coefficientsActuels"/>, avant même l'envoi —
    /// le serveur/domaine la détectait déjà (DomainException catchée plus
    /// bas), mais seulement après un aller-retour.
    ///
    /// Ignorée pendant <see cref="EstChargement"/> : <see cref="ChargerAsync"/>
    /// présélectionne <see cref="AnneeSelectionnee"/> automatiquement
    /// (confort), ce qui déclencherait sinon "Sélectionnez un niveau." dès
    /// l'ouverture de la fiche, avant toute interaction réelle.</summary>
    private void ValiderCoefficientInline()
    {
        if (EstChargement) return;

        ErreurCoefficient = NiveauSelectionne is null ? "Sélectionnez un niveau."
            : AnneeSelectionnee is null ? "Sélectionnez une année scolaire."
            : CoefficientSaisi is null or <= 0 ? "Le coefficient doit être strictement positif."
            : CoefficientSaisi > 999.99m ? "Le coefficient ne doit pas dépasser 999,99."
            : _coefficientsActuels.Any(c => c.NiveauClasseId == NiveauSelectionne.Id && c.AnneeScolaireId == AnneeSelectionnee.Id)
                ? "Un coefficient existe déjà pour ce niveau et cette année scolaire."
            : null;
    }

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
        EstSupprime = _matiere?.EstSupprime ?? false;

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
            _coefficientsActuels = coefficientsMatiere;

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

            RepeuplerAlertes(affectationsMatiere, coefficientsMatiere, tacheClasses.Result, niveauxParId, anneesParId);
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

    /// <summary>"Alertes" (2026-10-05, §54) : détecte une classe où cette
    /// matière est réellement enseignée (affectation) mais sans aucun
    /// coefficient configuré pour son (niveau, année) — ses notes dans cette
    /// matière ne compteraient jamais dans les moyennes de cette classe,
    /// sans que personne ne le voie ailleurs dans l'écran.</summary>
    private void RepeuplerAlertes(
        IReadOnlyList<AffectationEnseignantApiDto> affectationsMatiere,
        IReadOnlyList<CoefficientMatiereApiDto> coefficientsMatiere,
        IReadOnlyList<ClasseApiDto> toutesLesClasses,
        IReadOnlyDictionary<Guid, string> niveauxParId, IReadOnlyDictionary<Guid, string> anneesParId)
    {
        Alertes.Clear();

        var combosAvecCoefficient = coefficientsMatiere
            .Select(c => (c.NiveauClasseId, c.AnneeScolaireId))
            .ToHashSet();
        var idsClassesAvecMatiere = affectationsMatiere.Select(a => a.ClasseId).Distinct().ToHashSet();

        foreach (var classe in toutesLesClasses.Where(c => idsClassesAvecMatiere.Contains(c.Id)))
        {
            if (combosAvecCoefficient.Contains((classe.NiveauClasseId, classe.AnneeScolaireId))) continue;

            var niveau = niveauxParId.GetValueOrDefault(classe.NiveauClasseId, "—");
            var annee = anneesParId.GetValueOrDefault(classe.AnneeScolaireId, "—");
            Alertes.Add($"{classe.Nom} ({niveau}, {annee}) : aucun coefficient configuré — cette matière ne comptera pas dans les moyennes de cette classe.");
        }
    }

    /// <summary>Choisit l'année scolaire couvrant la date du jour, ou à
    /// défaut la plus récente par date de début — aucun champ "active" côté
    /// Api (AnneeScolaireApiDto ne le porte pas) : simple heuristique de
    /// confort pour présélectionner le formulaire d'ajout, jamais imposée.</summary>
    private static AnneeScolaireApiDto? ChoisirAnneeParDefaut(IReadOnlyList<AnneeScolaireApiDto> annees)
    {
        return AnneeActive.Pour(annees, DateTime.Today) ?? annees.OrderByDescending(a => a.DateDebut).FirstOrDefault(); // Travail 24c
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

        ValiderCoefficientInline();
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
    /// MatieresListeViewModel.ModifierMatiereCommand. Les champs affichés
    /// sont réappliqués après un enregistrement réussi (même patron que
    /// BasculerActifAsync sur les fiches Élève/Enseignant).</summary>
    [RelayCommand]
    private async Task ModifierAsync()
    {
        if (_matiere is null) return;
        MessageConfirmation = null;
        var vm = new ModifierMatiereViewModel(_matiere, _serviceMatieres);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);

        if (enregistre == true)
        {
            NomAffiche = vm.Nom;
            Code = string.IsNullOrWhiteSpace(vm.Code) ? null : vm.Code.Trim();
            CodeAffiche = Code is { Length: > 0 } ? $"Code {Code}" : string.Empty;
            Initiales = NomAffiche.Length >= 2 ? NomAffiche[..2].ToUpperInvariant() : NomAffiche.ToUpperInvariant();
            MessageConfirmation = $"{NomAffiche} a été modifiée avec succès.";
        }
    }

    /// <summary>"Archiver la matière" : DELETE /api/matieres/{id}, avec confirmation.
    /// Depuis le Point 10.1 de l'audit (2026-10-19), ce n'est plus une suppression
    /// définitive — "Réactiver" existe désormais (voir ReactiverAsync) — mais on revient
    /// quand même à la liste après confirmation : cette fiche ne recharge jamais ses
    /// propres données depuis l'Api, rester ici afficherait une fiche figée sur un état
    /// qui n'est plus celui d'une matière active.</summary>
    [RelayCommand]
    private async Task ArchiverAsync()
    {
        if (_matiere is null) return;

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette matière ?",
            $"{NomAffiche} sera archivée et ne sera plus visible dans la liste des matières actives.",
            ct => _serviceMatieres.ArchiverMatiereAsync(_matiere.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            NavigationDemandee?.Invoke(this, "matieres");
        }
    }

    /// <summary>"Réactiver" (visible seulement sur une matière archivée) : même
    /// permission que l'archivage. Contrairement à Archiver, reste sur la fiche et
    /// bascule EstSupprime en place — rien d'autre n'a changé pour justifier un retour
    /// à la liste.</summary>
    [RelayCommand]
    private async Task ReactiverAsync()
    {
        if (_matiere is null) return;

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Réactiver cette matière ?",
            $"{NomAffiche} redeviendra visible dans la liste des matières actives.",
            ct => _serviceMatieres.ReactiverMatiereAsync(_matiere.Id, ct),
            texteConfirmer: "Réactiver");

        if (confirme)
        {
            EstSupprime = false;
            MessageConfirmation = $"{NomAffiche} est de nouveau active.";
        }
    }
}
