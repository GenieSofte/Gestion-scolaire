using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.ViewModels.Examens;

/// <summary>
/// Un des deux onglets d'ExamensView (BEPC ou Baccalauréat), rebranché le
/// 2026-09-21 sur les vraies sessions/candidats (GET/POST
/// api/sessions-examen) — remplace le contenu littéral figé de la première
/// transcription. Un panneau ignore tout de l'autre : chacun cherche sa
/// propre session pour l'année scolaire active et gère son propre stepper.
///
/// Le choix des classes candidates reste un geste humain (voir le commentaire
/// de tête de CreerSessionExamenHandler) : aucune règle n'associe un niveau
/// de classe précis à BEPC/Bac dans le domaine actuel, donc CreerSessionAsync
/// propose la liste complète des classes de l'année et laisse l'utilisateur
/// cocher les siennes plutôt que de deviner un filtrage.
/// </summary>
public partial class SessionExamenPanneauViewModel : ObservableObject
{
    private readonly TypeExamenApi _type;
    private readonly ISessionExamenRepository _service;
    private readonly Func<IReadOnlyDictionary<Guid, EleveApiDto>> _elevesParId;
    private readonly Func<IReadOnlyDictionary<Guid, ClasseApiDto>> _classesParId;

    public string TitreType { get; }
    public Guid AnneeScolaireId { get; private set; }
    public string AnneeLibelle { get; private set; } = string.Empty;
    public IReadOnlyList<ClasseApiDto> ClassesDeLAnnee { get; private set; } = [];

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial string? Erreur { get; set; }

    [ObservableProperty]
    public partial SessionExamenApiDto? Session { get; set; }

    [ObservableProperty]
    public partial string Titre { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SousTitre { get; set; } = string.Empty;

    public ObservableCollection<CandidatExamenLigne> Candidats { get; } = [];

    [ObservableProperty]
    public partial string NoteCandidatsRestants { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnCoursAction { get; set; }

    // ---------- État du stepper (dérivé de Session.Etape) ----------

    public bool Etape1Fait => (int)(Session?.Etape ?? EtapeSessionExamenApi.ListeConstituee) > 0;
    public bool Etape1Courant => (Session?.Etape ?? EtapeSessionExamenApi.ListeConstituee) == EtapeSessionExamenApi.ListeConstituee;
    public bool Etape2Fait => (int)(Session?.Etape ?? EtapeSessionExamenApi.ListeConstituee) > 1;
    public bool Etape2Courant => Session?.Etape == EtapeSessionExamenApi.Transmise;
    public bool Etape3Fait => (int)(Session?.Etape ?? EtapeSessionExamenApi.ListeConstituee) > 2;
    public bool Etape3Courant => Session?.Etape == EtapeSessionExamenApi.Convoques;
    public bool Etape4Fait => Session?.Etape == EtapeSessionExamenApi.ResultatsRecus;

    public bool Etape1Actif => Etape1Fait || Etape1Courant;
    public bool Etape2Actif => Etape2Fait || Etape2Courant;
    public bool Etape3Actif => Etape3Fait || Etape3Courant;
    public bool Etape4Actif => Etape4Fait;

    public bool PeutExporter => Session is { Etape: EtapeSessionExamenApi.ListeConstituee };
    public bool PeutConvoquer => Session is { Etape: EtapeSessionExamenApi.Transmise };
    public bool PeutEnregistrerResultat => Session is { Etape: EtapeSessionExamenApi.Convoques };

    public SessionExamenPanneauViewModel(
        TypeExamenApi type, string titreType, ISessionExamenRepository service,
        Func<IReadOnlyDictionary<Guid, EleveApiDto>> elevesParId, Func<IReadOnlyDictionary<Guid, ClasseApiDto>> classesParId)
    {
        _type = type;
        TitreType = titreType;
        _service = service;
        _elevesParId = elevesParId;
        _classesParId = classesParId;
    }

    /// <summary>Recharge ce panneau pour l'année scolaire active — appelé au
    /// démarrage d'ExamensViewModel puis après chaque action qui change
    /// l'étape (création, export, convocation, résultat).</summary>
    public async Task ChargerAsync(
        Guid anneeScolaireId, string anneeLibelle, IReadOnlyList<ClasseApiDto> classesDeLAnnee, IReadOnlyList<SessionExamenApiDto> sessions, CancellationToken ct)
    {
        AnneeScolaireId = anneeScolaireId;
        AnneeLibelle = anneeLibelle;
        ClassesDeLAnnee = classesDeLAnnee;
        EstChargement = true;
        Erreur = null;
        Candidats.Clear();

        try
        {
            Session = sessions.FirstOrDefault(s => s.Type == _type && s.AnneeScolaireId == anneeScolaireId);
            if (Session is null)
            {
                Titre = $"Aucune session {TitreType} pour cette année scolaire";
                SousTitre = "Choisissez les classes concernées pour constituer la liste des candidats.";
                return;
            }

            var candidats = await _service.ObtenirCandidatsAsync(Session.Id, ct);
            var eleves = _elevesParId();
            var classes = _classesParId();

            foreach (var candidat in candidats.OrderBy(c => c.ClasseId))
            {
                if (!eleves.TryGetValue(candidat.EleveId, out var eleve)) continue;
                var nomClasse = classes.TryGetValue(candidat.ClasseId, out var classe) ? classe.Nom : "—";
                Candidats.Add(new CandidatExamenLigne(
                    candidat.Id, Session.Id, candidat.EleveId, candidat.ClasseId,
                    $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom), eleve.NumeroMatricule, nomClasse, candidat.Resultat));
            }

            var classesConcernees = Candidats.Select(c => c.Classe).Distinct().OrderBy(c => c, StringComparer.Ordinal);
            Titre = $"Session {TitreType} {AnneeLibelle}";
            SousTitre = Candidats.Count switch
            {
                0 => "Aucun candidat.",
                1 => $"1 candidat · {string.Join(", ", classesConcernees)}",
                _ => $"{Candidats.Count} candidats · {string.Join(", ", classesConcernees)}",
            };

            var admis = Candidats.Count(c => c.Resultat == ResultatExamenApi.Admis);
            var ajournes = Candidats.Count(c => c.Resultat == ResultatExamenApi.Ajourne);
            var enAttente = Candidats.Count - admis - ajournes;
            NoteCandidatsRestants = Session.Etape == EtapeSessionExamenApi.ResultatsRecus
                ? $"{admis} admis(e) · {ajournes} ajourné(e)(s)"
                : $"{enAttente} candidat(s) en attente de résultat.";

            OnPropertyChanged(nameof(Etape1Fait));
            OnPropertyChanged(nameof(Etape1Courant));
            OnPropertyChanged(nameof(Etape2Fait));
            OnPropertyChanged(nameof(Etape2Courant));
            OnPropertyChanged(nameof(Etape3Fait));
            OnPropertyChanged(nameof(Etape3Courant));
            OnPropertyChanged(nameof(Etape4Fait));
            OnPropertyChanged(nameof(Etape1Actif));
            OnPropertyChanged(nameof(Etape2Actif));
            OnPropertyChanged(nameof(Etape3Actif));
            OnPropertyChanged(nameof(Etape4Actif));
            OnPropertyChanged(nameof(PeutExporter));
            OnPropertyChanged(nameof(PeutConvoquer));
            OnPropertyChanged(nameof(PeutEnregistrerResultat));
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

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    /// <summary>"Créer la session" : ouvre la sélection manuelle des classes,
    /// recharge ce panneau si la session a été créée.</summary>
    [RelayCommand]
    private async Task CreerSessionAsync()
    {
        var vm = new NouvelleSessionExamenViewModel(_type, TitreType, AnneeScolaireId, ClassesDeLAnnee, _service);
        var cree = await ServiceModal.Instance.OuvrirAsync(vm);
        if (cree == true)
        {
            await RechargerAsync();
        }
    }

    /// <summary>Recharge ce panneau seul (même année/classes déjà connues),
    /// après une action qui vient de changer l'étape côté serveur.</summary>
    private async Task RechargerAsync()
    {
        var sessions = await _service.ObtenirSessionsExamenAsync(CancellationToken.None);
        await ChargerAsync(AnneeScolaireId, AnneeLibelle, ClassesDeLAnnee, sessions, CancellationToken.None);
    }

    /// <summary>Construit le CSV de la liste des candidats — le sélecteur de
    /// fichiers du système (Avalonia.Platform.Storage) reste hors de ce
    /// ViewModel, voir ExamensView.axaml.cs (même séparation que
    /// FinancesViewModel.ConstruireExportCsv).</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var builder = new StringBuilder();
        builder.AppendLine("Matricule;Nom;Prenom;Classe");
        foreach (var candidat in Candidats)
        {
            var (prenom, nom) = ScinderNom(candidat.Nom);
            builder.AppendLine($"{candidat.Matricule};{nom};{prenom};{candidat.Classe}");
        }

        var nomFichier = $"candidats-{TitreType.ToLowerInvariant()}-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    private static (string Prenom, string Nom) ScinderNom(string nomComplet)
    {
        var espace = nomComplet.IndexOf(' ');
        return espace < 0 ? (nomComplet, string.Empty) : (nomComplet[..espace], nomComplet[(espace + 1)..]);
    }

    /// <summary>Appelé par le code-behind UNIQUEMENT après que le fichier CSV
    /// a réellement été enregistré par l'utilisateur : si le sélecteur de
    /// fichiers est annulé, l'étape ne doit pas avancer côté serveur (la
    /// liste n'a alors pas vraiment été "transmise").</summary>
    public async Task ConfirmerExportAsync()
    {
        if (Session is null) return;

        EstEnCoursAction = true;
        Erreur = null;
        try
        {
            await _service.ExporterListeCandidatsAsync(Session.Id, CancellationToken.None);
            await RechargerAsync();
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
            EstEnCoursAction = false;
        }
    }

    [RelayCommand]
    private async Task ConvoquerAsync()
    {
        if (Session is null) return;

        await ServiceModal.Instance.ConfirmerAsync(
            "Marquer les candidats convoqués ?",
            $"Les {Candidats.Count} candidats de « {Titre} » seront marqués convoqués.",
            async ct =>
            {
                await _service.MarquerCandidatsConvoquesAsync(Session.Id, ct);
                await RechargerAsync();
            },
            texteConfirmer: "Marquer convoqués");
    }

    /// <summary>Enregistre le résultat d'un candidat puis recharge ce
    /// panneau — un rechargement complet (pas une simple mise à jour locale)
    /// est nécessaire pour refléter le passage automatique à l'étape
    /// "Résultats reçus" dès que le dernier candidat est traité (règle
    /// portée par EnregistrerResultatCandidatHandler, côté serveur).</summary>
    public async Task DefinirResultatAsync(CandidatExamenLigne ligne, ResultatExamenApi resultat)
    {
        if (Session is null) return;

        EstEnCoursAction = true;
        Erreur = null;
        try
        {
            await _service.EnregistrerResultatCandidatAsync(Session.Id, ligne.Id, resultat, CancellationToken.None);
            await RechargerAsync();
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
            EstEnCoursAction = false;
        }
    }
}
