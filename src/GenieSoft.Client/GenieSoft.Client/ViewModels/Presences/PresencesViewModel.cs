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
using GenieSoft.Client.ViewModels.Eleves;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Presences;

/// <summary>
/// Alimente PresencesView, à 2 onglets — "Faire l'appel" et "Registre des
/// absences" — tous deux réellement branchés sur l'Api.
///
/// PresenceDto (GET /api/presences) ne porte que des identifiants bruts
/// (EleveId, ClasseId, MotifAbsenceId) : les deux onglets croisent donc les
/// élèves/classes/motifs déjà chargés pour résoudre les noms affichés —
/// Classes, Élèves, Inscriptions, Motifs d'absence et Présences sont
/// chargés UNE SEULE FOIS à la construction, "Faire l'appel" ne refait
/// aucun appel réseau quand on change de classe/date, juste un recalcul
/// local (RafraichirLignesAppel).
///
/// Correction du 2026-09-20 (recommandation UX/UI validée) — trois défauts
/// corrigés d'un même mouvement :
///   1. Bug de confiance : reboucler Présent/Absent/Retard sur une ligne déjà
///      enregistrée (AppelLigne.ExisteDejaEnBase) changeait l'affichage sans
///      jamais rien envoyer au clic sur "Enregistrer l'appel" — cette
///      dernière modifie désormais réellement ces lignes (PUT
///      /api/presences/{id}, ModifierPresenceCommand côté serveur) au lieu
///      de les ignorer.
///   2. Motif d'absence : le CRUD "motifs d'absence" existait déjà côté Api
///      mais n'était référencé nulle part côté client — "Absent" n'envoyait
///      jamais de motif. Câblé pour de vrai (IMotifAbsenceRepository).
///   3. Recherche et tri du registre, réels ; bouton "Filtrer" (qui ne
///      recouvrait aucun filtre réel au-delà du chip déjà présent) retiré.
/// </summary>
public partial class PresencesViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IClasseRepository _serviceClasses;
    private readonly IEleveRepository _serviceEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IPresenceRepository _servicePresences;
    private readonly IMotifAbsenceRepository _serviceMotifs;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<PresenceApiDto> _presences = [];
    private IReadOnlyList<MotifAbsenceApiDto> _motifs = [];

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    // ---------- Onglet "Faire l'appel" ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPretAppel))]
    public partial bool EstChargementAppel { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPretAppel))]
    [NotifyPropertyChangedFor(nameof(AErreurAppel))]
    public partial string? ErreurChargementAppel { get; set; }

    public bool EstPretAppel => !EstChargementAppel && ErreurChargementAppel is null;
    public bool AErreurAppel => ErreurChargementAppel is not null;

    public ObservableCollection<ClasseApiDto> ClassesDisponibles { get; } = [];

    [ObservableProperty]
    public partial ClasseApiDto? ClasseSelectionnee { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateAppel { get; set; } = DateTimeOffset.Now.Date;

    public ObservableCollection<AppelLigne> LignesAppel { get; } = [];

    [ObservableProperty]
    public partial string TexteEffectifAppel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteResumePresents { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteResumeAbsents { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteResumeRetards { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnregistrementAppelEnCours { get; set; }

    [ObservableProperty]
    public partial string StatutEnregistrementAppel { get; set; } = string.Empty;

    partial void OnClasseSelectionneeChanged(ClasseApiDto? value) => RafraichirLignesAppel();
    partial void OnDateAppelChanged(DateTimeOffset? value) => RafraichirLignesAppel();

    // ---------- Onglet "Registre des absences" ----------

    /// <summary>Champ de recherche du table-toolbar (presences.html:295,
    /// data-table-search) : filtre réellement LignesRegistre (nom, matricule,
    /// classe) — voir AppliquerFiltreRegistre.</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Chip "Justification : En attente" (presences.html:303),
    /// purement locale — son retrait est purement visuel.</summary>
    [ObservableProperty]
    public partial bool FiltreJustificationVisible { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPretRegistre))]
    public partial bool EstChargementRegistre { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPretRegistre))]
    [NotifyPropertyChangedFor(nameof(AErreurRegistre))]
    public partial string? ErreurChargementRegistre { get; set; }

    public bool EstPretRegistre => !EstChargementRegistre && ErreurChargementRegistre is null;
    public bool AErreurRegistre => ErreurChargementRegistre is not null;

    /// <summary>Toutes les lignes du registre (Absent/Retard), non filtrées —
    /// source de vérité de <see cref="LignesRegistre"/>, reconstruite par
    /// RafraichirLignesRegistre puis rejouée à travers AppliquerFiltreRegistre
    /// à chaque changement de recherche/tri.</summary>
    private List<AbsenceLigne> _lignesRegistreCompletes = [];

    private string _colonneTriRegistre = "date";
    private bool _triRegistreDescendant = true;

    public ObservableCollection<AbsenceLigne> LignesRegistre { get; } = [];

    [ObservableProperty]
    public partial string TexteEnTeteRegistre { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int NombreLignesRegistre { get; set; }

    [ObservableProperty]
    public partial string StatutActionRegistre { get; set; } = string.Empty;

    /// <summary>Nombre de lignes actuellement cochées dans le registre.
    /// Recalculé par <see cref="RecalculerSelectionRegistre"/> à chaque
    /// changement de <see cref="AbsenceLigne.EstSelectionne"/> sur n'importe
    /// quelle ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionRegistreVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelectionRegistre))]
    public partial int NombreSelectionnesRegistre { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée (presences.html:467,
    /// data-bulk-bar hidden au départ) : apparaît dès qu'au moins une ligne
    /// est cochée.</summary>
    public bool BarreSelectionRegistreVisible => NombreSelectionnesRegistre > 0;

    /// <summary>Texte de la barre (presences.html:468, bulk-bar-count).</summary>
    public string TexteSelectionRegistre => $"{NombreSelectionnesRegistre} ligne(s) sélectionnée(s)";

    /// <summary>Case "tout sélectionner" de l'en-tête (presences.html:310,
    /// data-select-all), même simplification que les listes précédentes (pas
    /// d'état indéterminé). Porte sur les lignes actuellement affichées
    /// (après recherche/tri), pas sur tout le registre.</summary>
    public bool ToutSelectionneRegistre
    {
        get => LignesRegistre.Count > 0 && LignesRegistre.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in LignesRegistre) ligne.EstSelectionne = value;
        }
    }

    /// <summary>ServiceMotifsAbsence reste en ligne (HTTP) : pas encore d'équivalent
    /// SQLite local pour ce domaine — écart connu (voir la même remarque sur
    /// FinancesViewModel).</summary>
    public PresencesViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IPresenceRepository>(), new ServiceMotifsAbsence())
    {
    }

    public PresencesViewModel(
        IClasseRepository serviceClasses, IEleveRepository serviceEleves,
        IInscriptionRepository serviceInscriptions, IPresenceRepository servicePresences,
        IMotifAbsenceRepository serviceMotifs)
    {
        _serviceClasses = serviceClasses;
        _serviceEleves = serviceEleves;
        _serviceInscriptions = serviceInscriptions;
        _servicePresences = servicePresences;
        _serviceMotifs = serviceMotifs;
        _ = ChargerDonneesInitialesAsync();
    }

    private async Task ChargerDonneesInitialesAsync()
    {
        EstChargementAppel = true;
        ErreurChargementAppel = null;
        EstChargementRegistre = true;
        ErreurChargementRegistre = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargementAppel = "Vous devez être connecté pour faire l'appel.";
            ErreurChargementRegistre = "Vous devez être connecté pour consulter le registre des absences.";
            EstChargementAppel = false;
            EstChargementRegistre = false;
            return;
        }

        try
        {
            var classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            _eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            _inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            _motifs = await _serviceMotifs.ObtenirMotifsAbsenceAsync(CancellationToken.None);
            _presences = await _servicePresences.ObtenirPresencesAsync(CancellationToken.None);

            ClassesDisponibles.Clear();
            foreach (var classe in classes) ClassesDisponibles.Add(classe);

            RafraichirLignesRegistre();
            EstChargementRegistre = false;

            // ClasseSelectionnee déclenche RafraichirLignesAppel (OnClasseSelectionneeChanged) ;
            // affecté seulement maintenant que _eleves/_inscriptions/_presences/_motifs sont prêts.
            EstChargementAppel = false;
            ClasseSelectionnee = ClassesDisponibles.FirstOrDefault();
            if (ClasseSelectionnee is null) RafraichirLignesAppel();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargementAppel = ex.Message;
            ErreurChargementRegistre = ex.Message;
            EstChargementAppel = false;
            EstChargementRegistre = false;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargementAppel = TraducteurErreurs.VersMessageHumain(ex);
            ErreurChargementRegistre = TraducteurErreurs.VersMessageHumain(ex);
            EstChargementAppel = false;
            EstChargementRegistre = false;
        }
    }

    /// <summary>Reconstruit LignesAppel à partir des caches déjà chargés :
    /// aucun appel réseau, juste un filtrage local des élèves inscrits dans
    /// la classe choisie, préchargés avec leur présence et leur motif
    /// d'absence existants à la date choisie s'il y en a un.</summary>
    private void RafraichirLignesAppel()
    {
        LignesAppel.Clear();

        var classe = ClasseSelectionnee;
        var date = DateAppel?.Date;

        if (classe is null || date is null)
        {
            TexteEffectifAppel = "Sélectionnez une classe et une date.";
            RecalculerResumeAppel();
            return;
        }

        var elevesInscrits = _inscriptions
            .Where(i => i.ClasseId == classe.Id)
            .Select(i => _eleves.FirstOrDefault(e => e.Id == i.EleveId))
            .Where(e => e is not null)
            .Select(e => e!)
            .OrderBy(e => e.Nom).ThenBy(e => e.Prenom)
            .ToList();

        foreach (var eleve in elevesInscrits)
        {
            var presenceExistante = _presences.FirstOrDefault(
                p => p.EleveId == eleve.Id && p.ClasseId == classe.Id && p.Date.Date == date.Value);

            var statut = presenceExistante?.Statut switch
            {
                StatutPresenceApi.Absent => "absent",
                StatutPresenceApi.Retard => "retard",
                _ => "present",
            };

            var motifSelectionne = presenceExistante?.MotifAbsenceId is { } motifId
                ? _motifs.FirstOrDefault(m => m.Id == motifId)
                : null;

            var ligne = new AppelLigne(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom),
                eleve.NumeroMatricule, statut, existeDejaEnBase: presenceExistante is not null,
                presenceId: presenceExistante?.Id, motifsDisponibles: _motifs, motifSelectionne: motifSelectionne);
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(AppelLigne.Statut)) RecalculerResumeAppel();
            };
            LignesAppel.Add(ligne);
        }

        TexteEffectifAppel = elevesInscrits.Count switch
        {
            0 => "Aucun élève inscrit dans cette classe.",
            1 => "1 élève",
            _ => $"{elevesInscrits.Count} élèves",
        };

        RecalculerResumeAppel();
    }

    private void RecalculerResumeAppel()
    {
        var nombrePresents = LignesAppel.Count(l => l.EstPresent);
        var nombreAbsents = LignesAppel.Count(l => l.EstAbsent);
        var nombreRetards = LignesAppel.Count(l => l.EstRetard);

        var prefixe = ClasseSelectionnee is not null ? $"Aujourd'hui, {ClasseSelectionnee.Nom} " : string.Empty;
        TexteResumePresents = $"{prefixe}{nombrePresents} présent(s)";
        TexteResumeAbsents = $"{nombreAbsents} absent(s)";
        TexteResumeRetards = $"{nombreRetards} retard(s)";
    }

    /// <summary>Reconstruit _lignesRegistreCompletes à partir du cache de
    /// présences déjà chargé, filtré aux Absent/Retard (le "registre des
    /// ABSENCES" n'affiche jamais les présences, brief F2), résolu en noms
    /// d'élève/classe/motif — puis rejoue la recherche et le tri en cours
    /// (AppliquerFiltreRegistre) pour peupler LignesRegistre.</summary>
    private void RafraichirLignesRegistre()
    {
        var absencesEtRetards = _presences.Where(p => p.Statut is StatutPresenceApi.Absent or StatutPresenceApi.Retard).ToList();

        var lignes = new List<AbsenceLigne>();
        foreach (var presence in absencesEtRetards)
        {
            var eleve = _eleves.FirstOrDefault(e => e.Id == presence.EleveId);
            if (eleve is null) continue;

            var classe = ClassesDisponibles.FirstOrDefault(c => c.Id == presence.ClasseId);
            var motif = presence.MotifAbsenceId is { } motifId ? _motifs.FirstOrDefault(m => m.Id == motifId) : null;

            var ligne = new AbsenceLigne(
                presence.Id, eleve, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom),
                eleve.NumeroMatricule, classe?.Nom ?? "—", presence.Date,
                presence.Date.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR")),
                presence.Statut, presence.JustificationStatut ?? StatutJustificationApi.EnAttente, motif?.Libelle);
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(AbsenceLigne.EstSelectionne)) RecalculerSelectionRegistre();
            };
            lignes.Add(ligne);
        }

        _lignesRegistreCompletes = lignes;
        AppliquerFiltreRegistre();
    }

    /// <summary>Applique TermeRecherche (nom, matricule, classe) puis le tri
    /// en cours (_colonneTriRegistre/_triRegistreDescendant) sur
    /// _lignesRegistreCompletes, et republie le résultat dans LignesRegistre
    /// — jamais d'appel réseau, purement local.</summary>
    private void AppliquerFiltreRegistre()
    {
        IEnumerable<AbsenceLigne> requete = _lignesRegistreCompletes;

        if (!string.IsNullOrWhiteSpace(TermeRecherche))
        {
            var terme = TermeRecherche.Trim();
            requete = requete.Where(l =>
                l.Nom.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.Matricule.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.Classe.Contains(terme, StringComparison.OrdinalIgnoreCase));
        }

        requete = _colonneTriRegistre switch
        {
            "nom" => _triRegistreDescendant ? requete.OrderByDescending(l => l.Nom) : requete.OrderBy(l => l.Nom),
            "justification" => _triRegistreDescendant ? requete.OrderByDescending(l => l.JustificationLibelle) : requete.OrderBy(l => l.JustificationLibelle),
            _ => _triRegistreDescendant ? requete.OrderByDescending(l => l.DateAbsence) : requete.OrderBy(l => l.DateAbsence),
        };

        LignesRegistre.Clear();
        foreach (var ligne in requete) LignesRegistre.Add(ligne);

        NombreLignesRegistre = LignesRegistre.Count;
        TexteEnTeteRegistre = LignesRegistre.Count switch
        {
            0 => "Aucune absence ne correspond",
            1 => "1 absence ou retard",
            _ => $"{LignesRegistre.Count} absences et retards",
        };
        OnPropertyChanged(nameof(ToutSelectionneRegistre));
    }

    partial void OnTermeRechercheChanged(string value) => AppliquerFiltreRegistre();

    /// <summary>Boutons de tri de l'en-tête du registre (Élève/Date/
    /// Justification, presences.html:311/313/315) : un second clic sur la
    /// même colonne inverse le sens.</summary>
    [RelayCommand]
    private void TrierParRegistre(string colonne)
    {
        if (_colonneTriRegistre == colonne)
        {
            _triRegistreDescendant = !_triRegistreDescendant;
        }
        else
        {
            _colonneTriRegistre = colonne;
            _triRegistreDescendant = colonne == "date";
        }

        AppliquerFiltreRegistre();
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    private void RecalculerSelectionRegistre()
    {
        NombreSelectionnesRegistre = LignesRegistre.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionneRegistre));
    }

    [RelayCommand]
    private void RetirerFiltreJustification() => FiltreJustificationVisible = false;

    /// <summary>presences.html:471, data-bulk-clear : décoche toutes les
    /// lignes, ce qui referme la barre par le même chemin que n'importe quel
    /// décochage individuel (RecalculerSelectionRegistre, via l'abonnement du
    /// constructeur).</summary>
    [RelayCommand]
    private void AnnulerSelectionRegistre()
    {
        foreach (var ligne in LignesRegistre) ligne.EstSelectionne = false;
    }

    /// <summary>Envoie un appel Api pour chaque ligne de l'appel : une
    /// création (POST /api/presences) pour un élève sans présence
    /// existante ce jour-là, une modification (PUT /api/presences/{id}) pour
    /// un élève déjà enregistré (AppelLigne.ExisteDejaEnBase) — correction du
    /// 2026-09-20 : auparavant, ces dernières lignes étaient silencieusement
    /// ignorées, même après un changement réel de statut.</summary>
    [RelayCommand]
    private async Task EnregistrerAppel()
    {
        var classe = ClasseSelectionnee;
        var date = DateAppel?.Date;
        if (classe is null || date is null)
        {
            StatutEnregistrementAppel = "Sélectionnez une classe et une date avant d'enregistrer.";
            return;
        }

        if (LignesAppel.Count == 0)
        {
            StatutEnregistrementAppel = "Aucun élève à enregistrer pour cette classe.";
            return;
        }

        EstEnregistrementAppelEnCours = true;
        StatutEnregistrementAppel = "Enregistrement…";
        try
        {
            var nombreCrees = 0;
            var nombreModifies = 0;

            foreach (var ligne in LignesAppel)
            {
                var statut = ligne.Statut switch
                {
                    "absent" => StatutPresenceApi.Absent,
                    "retard" => StatutPresenceApi.Retard,
                    _ => StatutPresenceApi.Present,
                };
                var motifId = ligne.MotifSelectionne?.Id;

                if (ligne.ExisteDejaEnBase && ligne.PresenceId is { } presenceId)
                {
                    await _servicePresences.ModifierPresenceAsync(presenceId, new ModifierPresenceApiRequest(statut, motifId), CancellationToken.None);
                    nombreModifies++;
                }
                else
                {
                    var requete = new CreerPresenceApiRequest(ligne.EleveId, classe.Id, date.Value, statut, motifId);
                    await _servicePresences.CreerPresenceAsync(requete, CancellationToken.None);
                    nombreCrees++;
                }
            }

            _presences = await _servicePresences.ObtenirPresencesAsync(CancellationToken.None);
            RafraichirLignesAppel();
            RafraichirLignesRegistre();
            StatutEnregistrementAppel = $"Appel enregistré : {nombreCrees} présence(s) créée(s), {nombreModifies} modifiée(s).";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutEnregistrementAppel = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutEnregistrementAppel = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnregistrementAppelEnCours = false;
        }
    }

    /// <summary>"Marquer comme justifiée" du menu de ligne (visible seulement
    /// pour les lignes EnAttente, voir PresencesView.axaml).</summary>
    [RelayCommand]
    private async Task MarquerJustifiee(AbsenceLigne ligne)
    {
        try
        {
            await _servicePresences.JustifierAsync(
                ligne.PresenceId, new JustifierPresenceApiRequest(StatutJustificationApi.Justifiee), CancellationToken.None);
            ligne.Justification = StatutJustificationApi.Justifiee;
            StatutActionRegistre = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            StatutActionRegistre = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutActionRegistre = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    /// <summary>"Marquer comme justifiées" de la barre de sélection groupée :
    /// justifie chaque ligne cochée, une requête par ligne (l'Api n'expose pas
    /// d'action en masse).</summary>
    [RelayCommand]
    private async Task MarquerSelectionJustifiees()
    {
        var selection = LignesRegistre.Where(l => l.EstSelectionne).ToList();
        try
        {
            foreach (var ligne in selection)
            {
                await _servicePresences.JustifierAsync(
                    ligne.PresenceId, new JustifierPresenceApiRequest(StatutJustificationApi.Justifiee), CancellationToken.None);
                ligne.Justification = StatutJustificationApi.Justifiee;
            }
            StatutActionRegistre = string.Empty;
            AnnulerSelectionRegistre();
        }
        catch (AppelApiEchoueException ex)
        {
            StatutActionRegistre = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutActionRegistre = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    /// <summary>"Voir la fiche élève" du menu de ligne (presences.html:333,
    /// eleves.html) : navigue réellement vers la fiche élève, en reconstruisant
    /// un EleveLigne minimal depuis AbsenceLigne.Eleve — ContexteFicheEleve
    /// attend cette forme (voir ElevesListeViewModel.OuvrirFicheAsync).</summary>
    [RelayCommand]
    private void VoirFicheEleve(AbsenceLigne ligne)
    {
        ContexteFicheEleve.Prochain = new EleveLigne(
            ligne.Eleve.Id, ligne.Eleve.Prenom, ligne.Eleve.Nom, ligne.Eleve.NumeroMatricule, ligne.Eleve.Actif);
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }
}
