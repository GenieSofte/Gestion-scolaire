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
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Presences;

/// <summary>
/// Alimente PresencesView, à 2 onglets — "Faire l'appel" et "Registre des
/// absences" — tous deux réellement branchés sur l'Api, contrairement à la
/// maquette d'origine où AUCUNE donnée ne s'appuyait sur un vrai
/// enregistrement (brief F2 : bascule purement locale, "Enregistrer l'appel"
/// inerte).
///
/// PresenceDto (GET /api/presences) ne porte que des identifiants bruts
/// (EleveId, ClasseId) : les deux onglets croisent donc les élèves/classes
/// déjà chargés pour résoudre les noms affichés — Classes, Élèves et
/// Inscriptions sont chargés UNE SEULE FOIS à la construction, "Faire
/// l'appel" ne refait aucun appel réseau quand on change de classe/date,
/// juste un recalcul local (RafraichirLignesAppel).
///
/// L'Api n'empêchant pas les doublons (aucune contrainte d'unicité
/// élève+classe+date côté serveur), chaque ligne de l'appel précharge la
/// présence déjà enregistrée pour cet élève à cette date si elle existe
/// (AppelLigne.ExisteDejaEnBase) : "Enregistrer l'appel" n'envoie alors une
/// requête QUE pour les élèves qui n'en ont pas encore une ce jour-là.
/// </summary>
public partial class PresencesViewModel : ViewModelBase
{
    private readonly IClasseRepository _serviceClasses;
    private readonly IEleveRepository _serviceEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IPresenceRepository _servicePresences;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<PresenceApiDto> _presences = [];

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
    /// data-table-search) : lié pour que la saisie fonctionne comme un champ
    /// de texte ordinaire, mais ne filtre aucune ligne — purement visuel,
    /// aucune limite Api en jeu (voir 6a78c5f pour le même raisonnement sur
    /// ElevesListeView).</summary>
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
    /// d'état indéterminé).</summary>
    public bool ToutSelectionneRegistre
    {
        get => LignesRegistre.Count > 0 && LignesRegistre.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in LignesRegistre) ligne.EstSelectionne = value;
        }
    }

    public PresencesViewModel() : this(new ServiceClassesLocal(), new ServiceElevesLocal(), new ServiceInscriptionsLocal(), new ServicePresencesLocal())
    {
    }

    public PresencesViewModel(
        IClasseRepository serviceClasses, IEleveRepository serviceEleves,
        IInscriptionRepository serviceInscriptions, IPresenceRepository servicePresences)
    {
        _serviceClasses = serviceClasses;
        _serviceEleves = serviceEleves;
        _serviceInscriptions = serviceInscriptions;
        _servicePresences = servicePresences;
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
            _presences = await _servicePresences.ObtenirPresencesAsync(CancellationToken.None);

            ClassesDisponibles.Clear();
            foreach (var classe in classes) ClassesDisponibles.Add(classe);

            RafraichirLignesRegistre();
            EstChargementRegistre = false;

            // ClasseSelectionnee déclenche RafraichirLignesAppel (OnClasseSelectionneeChanged) ;
            // affecté seulement maintenant que _eleves/_inscriptions/_presences sont prêts.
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
        catch (DomainException ex)
        {
            ErreurChargementAppel = ex.Message;
            ErreurChargementRegistre = ex.Message;
            EstChargementAppel = false;
            EstChargementRegistre = false;
        }
    }

    /// <summary>Reconstruit LignesAppel à partir des caches déjà chargés :
    /// aucun appel réseau, juste un filtrage local des élèves inscrits dans
    /// la classe choisie, préchargés avec leur présence existante à la date
    /// choisie s'il y en a une.</summary>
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

            var ligne = new AppelLigne(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom),
                eleve.NumeroMatricule, statut, existeDejaEnBase: presenceExistante is not null);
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

    /// <summary>Reconstruit LignesRegistre à partir du cache de présences déjà
    /// chargé, filtré aux Absent/Retard (le "registre des ABSENCES" n'affiche
    /// jamais les présences, brief F2), résolu en noms d'élève/classe.</summary>
    private void RafraichirLignesRegistre()
    {
        LignesRegistre.Clear();

        var absencesEtRetards = _presences
            .Where(p => p.Statut is StatutPresenceApi.Absent or StatutPresenceApi.Retard)
            .OrderByDescending(p => p.Date)
            .ToList();

        foreach (var presence in absencesEtRetards)
        {
            var eleve = _eleves.FirstOrDefault(e => e.Id == presence.EleveId);
            if (eleve is null) continue;

            var classe = ClassesDisponibles.FirstOrDefault(c => c.Id == presence.ClasseId);

            var ligne = new AbsenceLigne(
                presence.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom),
                eleve.NumeroMatricule, classe?.Nom ?? "—",
                presence.Date.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR")),
                presence.Statut, presence.JustificationStatut ?? StatutJustificationApi.EnAttente);
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(AbsenceLigne.EstSelectionne)) RecalculerSelectionRegistre();
            };
            LignesRegistre.Add(ligne);
        }

        NombreLignesRegistre = absencesEtRetards.Count;
        TexteEnTeteRegistre = absencesEtRetards.Count switch
        {
            0 => "Aucune absence ni retard enregistré",
            1 => "1 absence ou retard enregistré",
            _ => $"{absencesEtRetards.Count} absences et retards enregistrés",
        };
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

    /// <summary>Envoie POST /api/presences pour chaque ligne de l'appel qui
    /// n'a pas déjà de présence enregistrée pour cette classe/date
    /// (AppelLigne.ExisteDejaEnBase) — jamais pour celles préchargées depuis
    /// une présence existante, pour éviter les doublons.</summary>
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

        var aEnregistrer = LignesAppel.Where(l => !l.ExisteDejaEnBase).ToList();
        if (aEnregistrer.Count == 0)
        {
            StatutEnregistrementAppel = "Tous les élèves ont déjà une présence enregistrée pour cette date.";
            return;
        }

        EstEnregistrementAppelEnCours = true;
        StatutEnregistrementAppel = "Enregistrement…";
        try
        {
            foreach (var ligne in aEnregistrer)
            {
                var statut = ligne.Statut switch
                {
                    "absent" => StatutPresenceApi.Absent,
                    "retard" => StatutPresenceApi.Retard,
                    _ => StatutPresenceApi.Present,
                };
                var requete = new CreerPresenceApiRequest(ligne.EleveId, classe.Id, date.Value, statut, MotifAbsenceId: null);
                await _servicePresences.CreerPresenceAsync(requete, CancellationToken.None);
            }

            _presences = await _servicePresences.ObtenirPresencesAsync(CancellationToken.None);
            RafraichirLignesAppel();
            RafraichirLignesRegistre();
            StatutEnregistrementAppel = $"Appel enregistré : {aEnregistrer.Count} présence(s) créée(s).";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutEnregistrementAppel = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutEnregistrementAppel = ex.Message;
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
        catch (DomainException ex)
        {
            StatutActionRegistre = ex.Message;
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
        catch (DomainException ex)
        {
            StatutActionRegistre = ex.Message;
        }
    }
}
