using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>
/// Alimente EmploiDuTempsView : module refondu le 2026-09-21 (recommandation
/// UX/UI validée) pour remplacer les deux écrans séparés en lecture seule
/// (EmploiDuTempsViewModel côté classe, EmploiDuTempsEnseignantViewModel côté
/// enseignant, tous deux supprimés) par UN SEUL écran, désormais accessible
/// depuis son propre item de sidebar ("emploi-du-temps", voir
/// Controls/AppShell.cs) en plus des deux points d'entrée contextuels déjà
/// existants (menu "…" d'une fiche Classe/Enseignant).
///
/// Modèle : chaque CreneauEdt est un cours récurrent hebdomadaire, valable
/// toute l'année scolaire (pas de notion de semaine calendaire précise —
/// aucune donnée de ce genre n'existe côté serveur aujourd'hui, donc aucun
/// sélecteur de semaine n'est affiché : mieux vaut ne montrer aucune
/// navigation temporelle qu'une navigation qui ne changerait jamais rien à
/// l'affichage).
///
/// Rendu : grille horaire (jours en colonnes, heures en rangées), pas la
/// liste de journées de l'ancienne version — un emploi du temps se lit d'un
/// coup d'œil sur une grille, c'est le composant qui justifie ce module.
/// Chaque colonne de jour est un Canvas dont la hauteur totale
/// (<see cref="HauteurGrille"/>) et la position de chaque créneau
/// (BlocCreneauEdt.Top/Hauteur) sont calculées ici en pixels — la vue se
/// contente de lier Canvas.Top/Height, aucun calcul de mise en page côté
/// XAML/code-behind.
///
/// Revue d'équipe du 2026-10-05 (structuration "adaptable à toute école",
/// voir RAPPORT.md) : les 7 jours sont désormais tous affichés (était 6,
/// Dimanche omis — verrou d'interface pur, voir <see cref="LibellesJours"/>)
/// et <see cref="MessageConfirmation"/> informe enfin l'utilisateur après
/// "Nouveau créneau"/"Modifier"/"Archiver" (jusqu'ici la grille se
/// recontentait de se recharger en silence). <see cref="ConstruireExportCsv"/>
/// ajoute aussi la capacité d'export (par classe ou par enseignant, selon le
/// mode actif) qui manquait entièrement à ce module.
/// </summary>
public sealed partial class EmploiDuTempsViewModel : ViewModelBase
{
    /// <summary>Les 7 jours (était limité à 6, Dimanche omis — revue
    /// d'équipe du 2026-10-05, voir RAPPORT.md) : CreneauEdt valide déjà
    /// JourSemaine de 1 à 7, aucune école de ce projet n'empêchait
    /// réellement Dimanche, seule cette grille le rendait inatteignable.</summary>
    private static readonly string[] LibellesJours = ["Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi", "Samedi", "Dimanche"];

    /// <summary>Échelle de la grille : 1.4 px/minute, soit 84px par heure —
    /// assez pour loger matière + sous-titre + salle sur un créneau d'une
    /// heure sans les tasser, sans non plus rendre la grille démesurément
    /// haute pour une journée de 8h-18h (840px, confortable dans le
    /// ScrollViewer qui enveloppe déjà tout l'écran).</summary>
    private const double PixelsParMinute = 1.4;

    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAnneeScolaireRepository _serviceAnnees;

    private readonly (Guid ClasseId, string ClasseNom)? _classeInitiale;
    private readonly (Guid EnseignantId, string EnseignantNom)? _enseignantInitial;

    private IReadOnlyList<CreneauEdtApiDto> _tousLesCreneaux = [];
    private IReadOnlyDictionary<Guid, string> _nomsMatieres = new Dictionary<Guid, string>();
    private IReadOnlyDictionary<Guid, string> _nomsEnseignants = new Dictionary<Guid, string>();
    private IReadOnlyDictionary<Guid, string> _nomsClasses = new Dictionary<Guid, string>();
    private IReadOnlyList<SujetEdtOption> _classesOptions = [];
    private IReadOnlyList<SujetEdtOption> _enseignantsOptions = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    /// <summary>true = grille "Par classe" (les colonnes montrent les cours
    /// d'une classe, sous-titrés par l'enseignant), false = "Par enseignant"
    /// (les colonnes montrent les cours d'un enseignant à travers ses
    /// classes, sous-titrés par la classe). Jamais les deux affichés à la
    /// fois — c'est le même sélecteur qui décide de la liste de sujets ET du
    /// sous-titre de chaque bloc.</summary>
    [ObservableProperty]
    public partial bool ModeClasse { get; set; } = true;

    [ObservableProperty]
    public partial IReadOnlyList<SujetEdtOption> Sujets { get; set; } = [];

    [ObservableProperty]
    public partial SujetEdtOption? SujetSelectionne { get; set; }

    public ObservableCollection<RepereHeureEdt> Reperes { get; } = [];

    public ObservableCollection<JourColonneEdt> Colonnes { get; } = [];

    [ObservableProperty]
    public partial double HauteurGrille { get; set; }

    [ObservableProperty]
    public partial bool ADesCreneaux { get; set; }

    /// <summary>Message de succès après "Nouveau créneau"/"Modifier le
    /// créneau"/"Archiver" (revue d'équipe du 2026-10-05) — jusqu'ici, la
    /// grille se recontentait de se recharger en silence après chacune de
    /// ces actions. Même mécanisme que MatieresListeViewModel.MessageConfirmation
    /// (RAPPORT.md §53) : effacé au début de chaque rechargement, posé après
    /// un rechargement réussi suite à une action.</summary>
    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }

    public EmploiDuTempsViewModel() : this(
        ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>())
    {
    }

    public EmploiDuTempsViewModel(
        ICreneauEdtRepository serviceCreneaux, IMatiereRepository serviceMatieres,
        IEnseignantRepository serviceEnseignants, IClasseRepository serviceClasses,
        IAnneeScolaireRepository serviceAnnees)
    {
        _serviceCreneaux = serviceCreneaux;
        _serviceMatieres = serviceMatieres;
        _serviceEnseignants = serviceEnseignants;
        _serviceClasses = serviceClasses;
        _serviceAnnees = serviceAnnees;

        _classeInitiale = ContexteEmploiDuTempsClasse.Prochain;
        ContexteEmploiDuTempsClasse.Prochain = null;
        _enseignantInitial = ContexteEmploiDuTempsEnseignant.Prochain;
        ContexteEmploiDuTempsEnseignant.Prochain = null;

        if (_enseignantInitial is not null && _classeInitiale is null)
            ModeClasse = false;

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        MessageConfirmation = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter l'emploi du temps.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheCreneaux = _serviceCreneaux.ObtenirCreneauxAsync(null, null, ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            await Task.WhenAll(tacheCreneaux, tacheMatieres, tacheEnseignants, tacheClasses);

            _tousLesCreneaux = tacheCreneaux.Result;
            _nomsMatieres = tacheMatieres.Result.ToDictionary(m => m.Id, m => m.Nom);
            _nomsEnseignants = tacheEnseignants.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");
            _nomsClasses = tacheClasses.Result.ToDictionary(c => c.Id, c => c.Nom);

            _classesOptions = tacheClasses.Result.OrderBy(c => c.Nom).Select(c => new SujetEdtOption(c.Id, c.Nom)).ToList();
            _enseignantsOptions = tacheEnseignants.Result.Where(e => e.Actif).OrderBy(e => e.Nom)
                .Select(e => new SujetEdtOption(e.Id, $"{e.Prenom} {e.Nom}")).ToList();

            Sujets = ModeClasse ? _classesOptions : _enseignantsOptions;
            SujetSelectionne =
                _classeInitiale is { } classe && ModeClasse ? Sujets.FirstOrDefault(s => s.Id == classe.ClasseId) :
                _enseignantInitial is { } enseignant && !ModeClasse ? Sujets.FirstOrDefault(s => s.Id == enseignant.EnseignantId) :
                Sujets.FirstOrDefault();

            ReprojeterGrille();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }

    [RelayCommand]
    private void BasculerModeClasse()
    {
        if (ModeClasse) return;
        ModeClasse = true;
        Sujets = _classesOptions;
        SujetSelectionne = Sujets.FirstOrDefault();
        MessageConfirmation = null;
    }

    [RelayCommand]
    private void BasculerModeEnseignant()
    {
        if (!ModeClasse) return;
        ModeClasse = false;
        Sujets = _enseignantsOptions;
        SujetSelectionne = Sujets.FirstOrDefault();
        MessageConfirmation = null;
    }

    partial void OnSujetSelectionneChanged(SujetEdtOption? value)
    {
        MessageConfirmation = null;
        ReprojeterGrille();
    }

    private void ReprojeterGrille()
    {
        Reperes.Clear();
        Colonnes.Clear();

        if (SujetSelectionne is null)
        {
            HauteurGrille = 0;
            ADesCreneaux = false;
            return;
        }

        var creneauxPertinents = (ModeClasse
                ? _tousLesCreneaux.Where(c => c.ClasseId == SujetSelectionne.Id)
                : _tousLesCreneaux.Where(c => c.EnseignantId == SujetSelectionne.Id))
            .ToList();

        ADesCreneaux = creneauxPertinents.Count > 0;

        // Plancher/plafond par défaut de la journée scolaire (8h-18h, RAPPORT.md
        // et retours utilisateur) — élargis seulement si un créneau réel déborde
        // (jamais resserrés en dessous, un créneau isolé à 10h ne doit pas faire
        // disparaître les heures creuses avant/après). Était à tort 7h en
        // plancher (2026-09-30) : la grille affichait une heure creuse
        // supplémentaire dès le premier chargement, jamais demandée.
        var heureMin = TimeSpan.FromHours(8);
        var heureMax = TimeSpan.FromHours(18);
        foreach (var creneau in creneauxPertinents)
        {
            var debutArrondi = TimeSpan.FromHours(Math.Floor(creneau.HeureDebut.TotalHours));
            var finArrondie = TimeSpan.FromHours(Math.Ceiling(creneau.HeureFin.TotalHours));
            if (debutArrondi < heureMin) heureMin = debutArrondi;
            if (finArrondie > heureMax) heureMax = finArrondie;
        }

        HauteurGrille = (heureMax - heureMin).TotalMinutes * PixelsParMinute;

        for (var heure = heureMin; heure <= heureMax; heure += TimeSpan.FromHours(1))
        {
            Reperes.Add(new RepereHeureEdt((heure - heureMin).TotalMinutes * PixelsParMinute, $"{heure.Hours}h"));
        }

        for (var jour = 1; jour <= 7; jour++)
        {
            var blocs = creneauxPertinents
                .Where(c => c.JourSemaine == jour)
                .OrderBy(c => c.HeureDebut)
                .Select(c =>
                {
                    var matiere = _nomsMatieres.GetValueOrDefault(c.MatiereId, "—");
                    var sousTitre = ModeClasse
                        ? _nomsEnseignants.GetValueOrDefault(c.EnseignantId, "—")
                        : _nomsClasses.GetValueOrDefault(c.ClasseId, "—");
                    return new BlocCreneauEdt(
                        c.Id,
                        (c.HeureDebut - heureMin).TotalMinutes * PixelsParMinute,
                        Math.Max((c.HeureFin - c.HeureDebut).TotalMinutes * PixelsParMinute - 2, 24),
                        matiere,
                        sousTitre,
                        c.Salle,
                        TeinteAvatar.IndexPourNom(matiere),
                        $"{c.HeureDebut:hh\\hmm} – {c.HeureFin:hh\\hmm}");
                })
                .ToList();
            Colonnes.Add(new JourColonneEdt(LibellesJours[jour - 1], blocs, HauteurGrille));
        }
    }

    [RelayCommand]
    private async Task NouveauCreneauAsync()
    {
        if (SujetSelectionne is null) return;

        var vm = ModeClasse
            ? new CreneauEdtViewModel(_tousLesCreneaux, SujetSelectionne, null, _serviceCreneaux, _serviceMatieres, _serviceEnseignants, _serviceClasses, _serviceAnnees)
            : new CreneauEdtViewModel(_tousLesCreneaux, null, SujetSelectionne, _serviceCreneaux, _serviceMatieres, _serviceEnseignants, _serviceClasses, _serviceAnnees);

        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerAsync();
            MessageConfirmation = "Le créneau a été créé.";
        }
    }

    [RelayCommand]
    private async Task ModifierCreneauAsync(Guid creneauId)
    {
        var creneau = _tousLesCreneaux.FirstOrDefault(c => c.Id == creneauId);
        if (creneau is null) return;

        var vm = new CreneauEdtViewModel(_tousLesCreneaux, creneau, _nomsClasses.GetValueOrDefault(creneau.ClasseId, "—"), _serviceCreneaux, _serviceMatieres, _serviceEnseignants, _serviceClasses, _serviceAnnees);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            var archive = vm.ArchiveReussi;
            await ChargerAsync();
            MessageConfirmation = archive ? "Le créneau a été archivé." : "Le créneau a été modifié.";
        }
    }

    /// <summary>Exporte l'emploi du temps actuellement affiché (le sujet
    /// sélectionné, dans le mode actif) — revue d'équipe du 2026-10-05,
    /// demande explicite : une grille 7 jours (Lundi→Dimanche) × heures
    /// (7h→18h, élargie si un créneau réel déborde — même logique
    /// d'élargissement que <see cref="ReprojeterGrille"/>, jamais resserrée
    /// en dessous), les cours placés à leur jour/heure. CSV plutôt qu'un
    /// nouveau format de grille (HTML/PDF) : reste dans la convention déjà
    /// en place sur Stages/Enseignants/Élèves/Classes/Matières, directement
    /// lisible comme une grille une fois ouvert dans un tableur.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        if (SujetSelectionne is null)
            return ("emploi-du-temps.csv", Encoding.UTF8.GetPreamble());

        var creneauxPertinents = (ModeClasse
                ? _tousLesCreneaux.Where(c => c.ClasseId == SujetSelectionne.Id)
                : _tousLesCreneaux.Where(c => c.EnseignantId == SujetSelectionne.Id))
            .ToList();

        var heureMin = TimeSpan.FromHours(7);
        var heureMax = TimeSpan.FromHours(18);
        foreach (var creneau in creneauxPertinents)
        {
            var debutArrondi = TimeSpan.FromHours(Math.Floor(creneau.HeureDebut.TotalHours));
            var finArrondie = TimeSpan.FromHours(Math.Ceiling(creneau.HeureFin.TotalHours));
            if (debutArrondi < heureMin) heureMin = debutArrondi;
            if (finArrondie > heureMax) heureMax = finArrondie;
        }

        var builder = new StringBuilder();
        builder.AppendLine(string.Join(';', ["Heure", .. LibellesJours]));

        for (var heure = heureMin; heure < heureMax; heure += TimeSpan.FromHours(1))
        {
            var heureSuivante = heure + TimeSpan.FromHours(1);
            var cellules = new List<string> { $"{heure.Hours}h-{heureSuivante.Hours}h" };

            for (var jour = 1; jour <= 7; jour++)
            {
                var creneau = creneauxPertinents.FirstOrDefault(c => c.JourSemaine == jour && c.HeureDebut < heureSuivante && heure < c.HeureFin);
                if (creneau is null)
                {
                    cellules.Add(string.Empty);
                    continue;
                }

                var matiere = _nomsMatieres.GetValueOrDefault(creneau.MatiereId, "—");
                var sousTitre = ModeClasse
                    ? _nomsEnseignants.GetValueOrDefault(creneau.EnseignantId, "—")
                    : _nomsClasses.GetValueOrDefault(creneau.ClasseId, "—");
                var texte = string.IsNullOrWhiteSpace(creneau.Salle) ? $"{matiere} ({sousTitre})" : $"{matiere} ({sousTitre}, {creneau.Salle})";
                cellules.Add(ChamperCsv(texte));
            }

            builder.AppendLine(string.Join(';', cellules));
        }

        var nomFichier = $"emploi-du-temps-{Slugifier(SujetSelectionne.Nom)}-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    private static string ChamperCsv(string valeur) =>
        valeur.Contains(';') || valeur.Contains('"') || valeur.Contains('\n')
            ? $"\"{valeur.Replace("\"", "\"\"")}\""
            : valeur;

    private static string Slugifier(string texte)
    {
        var builder = new StringBuilder();
        foreach (var caractere in texte.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(caractere)) builder.Append(caractere);
            else if (builder.Length > 0 && builder[^1] != '-') builder.Append('-');
        }

        var resultat = builder.ToString().Trim('-');
        return resultat.Length > 0 ? resultat : "emploi-du-temps";
    }
}
