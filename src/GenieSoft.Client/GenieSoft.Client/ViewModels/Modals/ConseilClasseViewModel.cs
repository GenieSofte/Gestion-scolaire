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
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Une matière dont on peut écrire les appréciations (celles qui ont au moins une évaluation retenue pour la période).</summary>
public sealed record ChoixMatiereAppreciation(Guid Id, string Nom)
{
    public override string ToString() => Nom;
}

/// <summary>Crée la modale « Conseil de classe » (RAPPORT.md §121) ; sert aussi à la remplacer dans les tests de l'écran Notes.</summary>
public interface IFabriqueConseilClasse
{
    ConseilClasseViewModel Creer(Guid classeId, Guid periodeId, string nomClasse, string nomPeriode);
}

/// <summary>La fabrique de production : rassemble les services dont la modale a besoin.</summary>
public sealed class FabriqueConseilClasse(
    IServiceApercuBulletin apercu, IEleveRepository eleves, IMatiereRepository matieres, IEtablissementRepository etablissement,
    IConseilClasseRepository conseil) : IFabriqueConseilClasse
{
    public ConseilClasseViewModel Creer(Guid classeId, Guid periodeId, string nomClasse, string nomPeriode) =>
        new(classeId, periodeId, nomClasse, nomPeriode, apercu, eleves, matieres, etablissement, conseil);
}

/// <summary>
/// Modale « Conseil de classe » d'une classe pour une période (RAPPORT.md §121, lot 4 du §114.9). Deux onglets :
/// <list type="bullet">
/// <item><b>Décisions du conseil</b> : une ligne par élève (rang, moyenne, absences tirées des Présences, conduite, travail, distinction, décision,
/// appréciation générale). La distinction et la décision partent de la proposition automatique du moteur ; s'en écarter demande un motif. Réservé à qui
/// peut générer les bulletins (la direction).</item>
/// <item><b>Appréciations par matière</b> : le texte de l'enseignant sur chaque élève, matière par matière. Réservé à qui peut saisir des notes.</item>
/// </list>
/// Tous les chiffres viennent du moteur du Domaine (le même que l'aperçu du bulletin), donc fonctionnent hors ligne. Ce qui est enregistré apparaît
/// sur le bulletin de l'élève. Ferme en transmettant le dernier message de succès (ou null si rien n'a été enregistré).
/// </summary>
public sealed partial class ConseilClasseViewModel : ModalViewModelBase<string?>
{
    private readonly Guid _classeId;
    private readonly Guid _periodeId;
    private readonly IServiceApercuBulletin _apercu;
    private readonly IEleveRepository _eleves;
    private readonly IMatiereRepository _matieres;
    private readonly IEtablissementRepository _etablissement;
    private readonly IConseilClasseRepository _conseil;

    /// <summary>Les lignes d'élèves de l'onglet « Appréciations », gardées par matière pour ne rien perdre en changeant de matière.</summary>
    private readonly Dictionary<Guid, List<LigneAppreciation>> _lignesParMatiere = [];

    private IReadOnlyList<(Guid EleveId, string Nom)> _roster = [];
    private IReadOnlyDictionary<(Guid EleveId, Guid MatiereId), string> _appreciations = new Dictionary<(Guid, Guid), string>();
    private string? _dernierMessage;

    public ConseilClasseViewModel(
        Guid classeId, Guid periodeId, string nomClasse, string nomPeriode, IServiceApercuBulletin apercu, IEleveRepository eleves,
        IMatiereRepository matieres, IEtablissementRepository etablissement, IConseilClasseRepository conseil)
    {
        _classeId = classeId;
        _periodeId = periodeId;
        NomClasse = nomClasse;
        NomPeriode = nomPeriode;
        _apercu = apercu;
        _eleves = eleves;
        _matieres = matieres;
        _etablissement = etablissement;
        _conseil = conseil;

        PeutDecider = GardeDroits.Autorise(CodesPermission.BulletinGenerer);
        PeutApprecier = GardeDroits.Autorise(CodesPermission.NoteCreer);
        OngletAppreciations = !PeutDecider && PeutApprecier;
        Chargement = ChargerAsync();
    }

    /// <summary>Le dernier chargement : les tests l'attendent avant de lire les lignes.</summary>
    public Task Chargement { get; }

    public string NomClasse { get; }

    public string NomPeriode { get; }

    public string Titre => $"Conseil de classe · {NomClasse} · {NomPeriode}";

    /// <summary>Peut enregistrer les décisions du conseil (droit de générer les bulletins) ; sinon la grille est en lecture seule.</summary>
    public bool PeutDecider { get; }

    /// <summary>Peut écrire des appréciations (droit de saisir des notes) ; sinon l'onglet est en lecture seule.</summary>
    public bool PeutApprecier { get; }

    public ObservableCollection<LigneConseil> Lignes { get; } = [];

    public ObservableCollection<ChoixMatiereAppreciation> Matieres { get; } = [];

    public ObservableCollection<LigneAppreciation> LignesAppreciations { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherContenu))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherContenu))]
    public partial string? ErreurChargement { get; set; }

    public bool AfficherContenu => !EstChargement && ErreurChargement is null;

    /// <summary>Vrai : l'onglet « Appréciations par matière » est affiché ; faux : « Décisions du conseil ».</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OngletDecisions), nameof(MontrerEnregistrerDecisions), nameof(MontrerEnregistrerAppreciations))]
    public partial bool OngletAppreciations { get; set; }

    public bool OngletDecisions => !OngletAppreciations;

    /// <summary>« Enregistrer le conseil de classe » n'est proposé que sur son onglet, et à qui en a le droit.</summary>
    public bool MontrerEnregistrerDecisions => OngletDecisions && PeutDecider;

    public bool MontrerEnregistrerAppreciations => OngletAppreciations && PeutApprecier;

    [ObservableProperty]
    public partial ChoixMatiereAppreciation? MatiereSelectionnee { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }

    /// <summary>« 28 élèves · 3 propositions modifiées », rappelé au-dessus de la grille.</summary>
    public string ResumeEcarts
    {
        get
        {
            var ecarts = Lignes.Count(l => l.EstEcart);
            return $"{Pluriel(Lignes.Count, "élève", "élèves")} · "
                   + (ecarts == 0 ? "aucune proposition modifiée" : $"{ecarts.ToString(CultureInfo.InvariantCulture)} {(ecarts == 1 ? "proposition modifiée" : "propositions modifiées")}");
        }
    }

    partial void OnMatiereSelectionneeChanged(ChoixMatiereAppreciation? value)
    {
        LignesAppreciations.Clear();
        if (value is null)
        {
            return;
        }

        if (!_lignesParMatiere.TryGetValue(value.Id, out var lignes))
        {
            lignes = _roster
                .Select(e => new LigneAppreciation(e.EleveId, e.Nom, _appreciations.TryGetValue((e.EleveId, value.Id), out var texte) ? texte : null))
                .ToList();
            _lignesParMatiere[value.Id] = lignes;
        }

        foreach (var ligne in lignes)
        {
            LignesAppreciations.Add(ligne);
        }
    }

    private async Task ChargerAsync()
    {
        try
        {
            var ct = CancellationToken.None;
            var apercu = await _apercu.CalculerAsync(_classeId, _periodeId, ct);
            if (!apercu.Resultat.EstCalculable)
            {
                ErreurChargement = ServiceDocumentsBulletin.MessageCoefficientsManquants(
                    apercu.Resultat.MatieresSansCoefficient, "Le conseil de classe ne peut pas être préparé", "puis rouvrez le conseil de classe");
                return;
            }

            var tacheEleves = _eleves.ObtenirElevesAsync(ct);
            var tacheMatieres = _matieres.ObtenirMatieresAsync(ct);
            var tacheEtablissement = _etablissement.ObtenirEtablissementAsync(ct);
            var tacheDecisions = _conseil.ObtenirDecisionsAsync(_classeId, _periodeId, ct);
            var tacheAppreciations = _conseil.ObtenirAppreciationsAsync(_periodeId, ct);
            var tacheSanctions = _conseil.CompterSanctionsAsync(_classeId, _periodeId, ct);
            await Task.WhenAll(tacheEleves, tacheMatieres, tacheEtablissement, tacheDecisions, tacheAppreciations, tacheSanctions);

            var elevesParId = tacheEleves.Result.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());
            var decisions = tacheDecisions.Result.GroupBy(d => d.EleveId).ToDictionary(g => g.Key, g => g.First());
            var seuil = tacheEtablissement.Result.SeuilMoyennePassage;
            var defautConduite = tacheEtablissement.Result.NoteConduiteParDefaut;
            var sanctions = tacheSanctions.Result;
            var regles = apercu.Modele.Calcul;
            var presentation = apercu.Modele.Presentation;
            var distinctions = regles.Distinctions.OrderByDescending(d => d.Seuil).Select(d => d.Libelle).ToList();
            var decisionsPossibles = new[] { regles.LibelleDecisionFavorable, regles.LibelleDecisionDefavorable }.Concat(regles.AutresDecisions).ToList();

            string NomDe(Guid id) => elevesParId.TryGetValue(id, out var e) ? $"{e.Prenom} {e.Nom}" : "Élève introuvable";

            // Par rang (les élèves sans rang à la fin), puis par nom : l'ordre de lecture d'un conseil de classe.
            var ordonnes = apercu.Resultat.Eleves
                .OrderBy(e => e.Rang?.Valeur ?? int.MaxValue)
                .ThenBy(e => NomDe(e.EleveId), StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            foreach (var calcul in ordonnes)
            {
                var assiduite = apercu.Assiduite.TryGetValue(calcul.EleveId, out var a) ? a : AssiduiteEleve.Aucune;
                var distinctionProposee = calcul.DistinctionProposee;
                var decisionProposee = MoteurBulletin.ProposerDecision(regles, calcul.MoyenneGenerale, seuil);
                decisions.TryGetValue(calcul.EleveId, out var enregistree);
                Lignes.Add(new LigneConseil(
                    calcul.EleveId, NomDe(calcul.EleveId),
                    calcul.Rang is { } rang ? $"{rang.Valeur.ToString(CultureInfo.InvariantCulture)}{(rang.ExAequo ? " ex" : string.Empty)}" : "—",
                    calcul.MoyenneGenerale is { } moyenne ? MoteurBulletin.Format(moyenne) : "—",
                    assiduite.Absences.ToString(CultureInfo.InvariantCulture),
                    presentation.ChoixConduite, presentation.ChoixTravail, distinctions, decisionsPossibles,
                    distinctionProposee, decisionProposee, enregistree,
                    defautConduite, assiduite.Absences - assiduite.AbsencesJustifiees, sanctions.TryGetValue(calcul.EleveId, out var s) ? s : 0));
            }

            foreach (var ligne in Lignes)
            {
                ligne.PropertyChanged += (_, _) => OnPropertyChanged(nameof(ResumeEcarts));
            }

            OnPropertyChanged(nameof(ResumeEcarts));

            _roster = ordonnes.Select(e => (e.EleveId, NomDe(e.EleveId))).ToList();
            _appreciations = tacheAppreciations.Result
                .GroupBy(x => (x.EleveId, x.MatiereId))
                .ToDictionary(g => g.Key, g => g.First().Texte);

            var nomsMatieres = tacheMatieres.Result.GroupBy(m => m.Id).ToDictionary(g => g.Key, g => g.First().Nom);
            foreach (var matiere in apercu.MatieresEvaluees
                         .Select(id => new ChoixMatiereAppreciation(id, nomsMatieres.TryGetValue(id, out var nom) ? nom : "Matière supprimée"))
                         .OrderBy(m => m.Nom, StringComparer.CurrentCultureIgnoreCase))
            {
                Matieres.Add(matiere);
            }

            MatiereSelectionnee = Matieres.FirstOrDefault();
        }
        catch (Exception ex)
        {
            // Toute panne de lecture a son message, jamais technique.
            ErreurChargement = ex is ApercuBulletinImpossibleException
                ? ex.Message
                : $"Le conseil de classe n'a pas pu être chargé. {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstChargement = false;
        }
    }

    [RelayCommand]
    private void ChoisirDecisions() => OngletAppreciations = false;

    [RelayCommand]
    private void ChoisirAppreciations() => OngletAppreciations = true;

    [RelayCommand]
    private async Task EnregistrerConseilAsync()
    {
        if (!PeutDecider || EstEnCours)
        {
            return;
        }

        MessageErreur = null;
        MessageConfirmation = null;

        // Toutes les lignes sont contrôlées d'un coup : chaque message apparaît sous son champ, pas seulement le premier.
        var invalides = Lignes.Where(l => !l.Valider()).ToList();
        if (invalides.Count > 0)
        {
            var premiere = invalides[0];
            MessageErreur = premiere.MotifErreur is { } motif && motif.StartsWith("Indiquez pourquoi", StringComparison.Ordinal)
                ? $"Indiquez pourquoi {premiere.SujetEcart} {De(premiere.Nom)} diffère de la proposition."
                : premiere.MotifConduiteErreur is not null && premiere.NoteConduiteErreur is null && premiere.MotifErreur is null && premiere.AppreciationErreur is null
                    ? $"Indiquez le motif de la baisse de conduite {De(premiere.Nom)}."
                    : "Corrigez les champs signalés en rouge, puis réessayez.";
            return;
        }

        EstEnCours = true;
        try
        {
            await _conseil.EnregistrerDecisionsAsync(_classeId, _periodeId, Lignes.Select(l => l.VersSaisie()).ToList(), CancellationToken.None);
            var ecarts = Lignes.Count(l => l.EstEcart);
            _dernierMessage = MessageConfirmation =
                $"Conseil de classe de {NomClasse} enregistré ({Pluriel(Lignes.Count, "élève", "élèves")}, "
                + (ecarts == 0 ? "aucune proposition modifiée" : $"{ecarts.ToString(CultureInfo.InvariantCulture)} {(ecarts == 1 ? "proposition modifiée" : "propositions modifiées")}")
                + ").";
        }
        catch (DomainException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = "Le conseil de classe n'a pas été enregistré ; vos saisies restent à l'écran. Réessayez.";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private async Task EnregistrerAppreciationsAsync()
    {
        if (!PeutApprecier || EstEnCours || MatiereSelectionnee is not { } matiere)
        {
            return;
        }

        MessageErreur = null;
        MessageConfirmation = null;

        if (LignesAppreciations.Count(l => !l.Valider()) > 0)
        {
            MessageErreur = "Corrigez les appréciations signalées en rouge, puis réessayez.";
            return;
        }

        EstEnCours = true;
        try
        {
            await _conseil.EnregistrerAppreciationsAsync(matiere.Id, _periodeId, LignesAppreciations.Select(l => l.VersSaisie()).ToList(), CancellationToken.None);
            var ecrites = LignesAppreciations.Count(l => !string.IsNullOrWhiteSpace(l.Texte));
            _dernierMessage = MessageConfirmation = ecrites == 0
                ? $"Les appréciations de {NomClasse} · {matiere.Nom} sont vides."
                : $"{ecrites.ToString(CultureInfo.InvariantCulture)} {(ecrites == 1 ? "appréciation enregistrée" : "appréciations enregistrées")} pour {NomClasse} · {matiere.Nom}.";
        }
        catch (DomainException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = "Les appréciations n'ont pas été enregistrées ; vos textes restent à l'écran. Réessayez.";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    /// <summary>« Fermer » : transmet le dernier message de succès à l'écran Notes (ou null si rien n'a été enregistré).</summary>
    [RelayCommand]
    private void Terminer()
    {
        if (!EstEnCours)
        {
            Fermer(_dernierMessage);
        }
    }

    private static string Pluriel(int n, string singulier, string pluriel) =>
        $"{n.ToString(CultureInfo.InvariantCulture)} {(n > 1 ? pluriel : singulier)}";

    /// <summary>« d'Aminata Souleymane », « de Moussa Ali » (élision devant une voyelle).</summary>
    private static string De(string nom) =>
        nom.Length > 0 && "aeiouyàâéèêëîïôûhAEIOUYÀÂÉÈÊËÎÏÔÛH".Contains(nom[0]) ? $"d'{nom}" : $"de {nom}";
}
