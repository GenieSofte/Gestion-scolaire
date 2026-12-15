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
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Examens;

/// <summary>
/// Un onglet d'ExamensView (BEPC, Baccalauréat, ou un examen professionnel
/// CAP/BEP/Bac Pro/BTS dès qu'il est configuré par l'établissement — voir
/// ExamensViewModel), rebranché le 2026-09-21 sur les vraies sessions/candidats
/// (GET/POST api/sessions-examen), puis dynamisé le 2026-10-06 (audit §59) :
/// recherche/filtres/tri/pagination sur les candidats, chargement/actions
/// visiblement en cours, message de succès distinct par action,
/// <see cref="DomainException"/> catchée partout. Un panneau ignore tout de
/// l'autre : chacun cherche sa propre session pour l'année scolaire active et
/// gère son propre stepper.
///
/// Les classes proposées à la création (voir <see cref="ClassesEligibles"/>)
/// sont désormais bornées par le niveau (ExamensViewModel ne transmet que les
/// classes dont le niveau est associé à ce type d'examen, voir
/// NiveauClasse.TypeExamenAssocie) — fini la liste complète de toutes les
/// classes de l'année, non filtrée par niveau.
/// </summary>
public partial class SessionExamenPanneauViewModel : ObservableObject
{
    private const int TaillePage = 20;

    private readonly TypeExamenApi _type;
    private readonly ISessionExamenRepository _service;
    private readonly Func<IReadOnlyDictionary<Guid, EleveApiDto>> _elevesParId;
    private readonly Func<IReadOnlyDictionary<Guid, ClasseApiDto>> _classesParId;

    private List<CandidatExamenLigne> _candidatsTous = [];

    public TypeExamenApi Type => _type;
    public string TitreType { get; }
    public Guid AnneeScolaireId { get; private set; }
    public string AnneeLibelle { get; private set; } = string.Empty;
    public IReadOnlyList<ClasseApiDto> ClassesEligibles { get; private set; } = [];

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial string? Erreur { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    [ObservableProperty]
    public partial SessionExamenApiDto? Session { get; set; }

    [ObservableProperty]
    public partial string Titre { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SousTitre { get; set; } = string.Empty;

    /// <summary>Page actuellement affichée (recherche/filtres/tri déjà
    /// appliqués) — <see cref="Candidats"/> reste la source complète pour les
    /// comptages, l'export CSV et la sélection de résultat.</summary>
    public ObservableCollection<CandidatExamenLigne> CandidatsAffiches { get; } = [];

    public IReadOnlyList<CandidatExamenLigne> Candidats => _candidatsTous;

    [ObservableProperty]
    public partial string? TexteRecherche { get; set; }

    [ObservableProperty]
    public partial string? FiltreClasse { get; set; }

    [ObservableProperty]
    public partial ResultatExamenApi? FiltreResultat { get; set; }

    public IReadOnlyList<OptionResultatExamen> OptionsResultat => OptionsResultatExamen.Toutes;

    [ObservableProperty]
    public partial OptionResultatExamen OptionResultatSelectionnee { get; set; } = OptionsResultatExamen.Toutes[0];

    public IReadOnlyList<string> ClassesDisponiblesFiltre =>
        _candidatsTous.Select(c => c.Classe).Distinct().OrderBy(c => c, StringComparer.Ordinal).ToList();

    [ObservableProperty]
    public partial int PageActuelle { get; set; } = 1;

    [ObservableProperty]
    public partial int NombreDePages { get; set; } = 1;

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

    // Droits ajoutés le 2026-10-30 : mêmes droits que ServiceSessionsExamenLocal.
    public bool PeutCreerSession { get; } = GardeDroits.Autorise(CodesPermission.SessionExamenCreer);
    public bool PeutExporter => Session is { Etape: EtapeSessionExamenApi.ListeConstituee } && !EstEnCoursAction && GardeDroits.Autorise(CodesPermission.SessionExamenTransmettre);
    public bool PeutConvoquer => Session is { Etape: EtapeSessionExamenApi.Transmise } && !EstEnCoursAction && GardeDroits.Autorise(CodesPermission.SessionExamenConvoquer);
    public bool PeutEnregistrerResultat => Session is { Etape: EtapeSessionExamenApi.Convoques } && !EstEnCoursAction && GardeDroits.Autorise(CodesPermission.CandidatExamenEnregistrerResultat);

    /// <summary>Point 12.1 de l'audit (retour en arrière) — annule <see cref="ConvoquerAsync"/>/
    /// <see cref="ConfirmerExportAsync"/> respectivement, chacune gagnant son bouton inverse
    /// exactement à l'étape où l'action directe redevient impossible (les deux boutons d'une
    /// même étape — avancer/annuler — ne sont donc jamais visibles en même temps).</summary>
    public bool PeutAnnulerTransmission => Session is { Etape: EtapeSessionExamenApi.Transmise } && !EstEnCoursAction && GardeDroits.Autorise(CodesPermission.SessionExamenTransmettre);
    public bool PeutAnnulerConvocation => Session is { Etape: EtapeSessionExamenApi.Convoques } && !EstEnCoursAction && GardeDroits.Autorise(CodesPermission.SessionExamenConvoquer);

    /// <summary>Point 12.2 de l'audit (ajout de classe après création) — classes du niveau
    /// associé à cet examen mais pas encore représentées dans cette session, proposables tant
    /// qu'elle n'est pas encore transmise.</summary>
    public bool PeutAjouterClasse => Session is { Etape: EtapeSessionExamenApi.ListeConstituee } && !EstEnCoursAction && PeutCreerSession;

    public IReadOnlyList<ClasseApiDto> ClassesDisponiblesPourAjout => PeutAjouterClasse
        ? ClassesEligibles.Where(c => !_candidatsTous.Any(candidat => candidat.ClasseId == c.Id)).ToList()
        : [];

    [ObservableProperty]
    public partial ClasseApiDto? ClasseAAjouter { get; set; }

    /// <summary>Point 12.3 de l'audit (détection automatique des inscriptions) — nombre
    /// d'élèves inscrits après coup dans une classe déjà représentée dans cette session, pas
    /// encore candidats. Rechargé par <see cref="ChargerAsync"/>, toujours 0 une fois transmise
    /// (le serveur applique lui-même cette règle, voir DetecterNouveauxCandidatsHandler).</summary>
    [ObservableProperty]
    public partial int NombreCandidatsDetectes { get; set; }

    public bool PeutAjouterCandidatsDetectes => NombreCandidatsDetectes > 0 && !EstEnCoursAction && PeutCreerSession;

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

    partial void OnEstEnCoursActionChanged(bool value)
    {
        OnPropertyChanged(nameof(PeutExporter));
        OnPropertyChanged(nameof(PeutConvoquer));
        OnPropertyChanged(nameof(PeutEnregistrerResultat));
        OnPropertyChanged(nameof(PeutAnnulerTransmission));
        OnPropertyChanged(nameof(PeutAnnulerConvocation));
        OnPropertyChanged(nameof(PeutAjouterClasse));
        OnPropertyChanged(nameof(PeutAjouterCandidatsDetectes));
    }

    partial void OnTexteRechercheChanged(string? value) { PageActuelle = 1; RafraichirAffichage(); }
    partial void OnFiltreClasseChanged(string? value) { PageActuelle = 1; RafraichirAffichage(); }
    partial void OnFiltreResultatChanged(ResultatExamenApi? value) { PageActuelle = 1; RafraichirAffichage(); }
    partial void OnPageActuelleChanged(int value) => RafraichirAffichage();
    partial void OnOptionResultatSelectionneeChanged(OptionResultatExamen value) => FiltreResultat = value.Valeur;

    /// <summary>Recharge ce panneau pour l'année scolaire active — appelé au
    /// démarrage d'ExamensViewModel puis après chaque action qui change
    /// l'étape (création, export, convocation, résultat).</summary>
    public async Task ChargerAsync(
        Guid anneeScolaireId, string anneeLibelle, IReadOnlyList<ClasseApiDto> classesEligibles, IReadOnlyList<SessionExamenApiDto> sessions, CancellationToken ct)
    {
        AnneeScolaireId = anneeScolaireId;
        AnneeLibelle = anneeLibelle;
        ClassesEligibles = classesEligibles;
        EstChargement = true;
        Erreur = null;
        _candidatsTous = [];
        CandidatsAffiches.Clear();

        try
        {
            Session = sessions.FirstOrDefault(s => s.Type == _type && s.AnneeScolaireId == anneeScolaireId);
            if (Session is null)
            {
                Titre = $"Aucune session {TitreType} pour cette année scolaire";
                SousTitre = ClassesEligibles.Count == 0
                    ? $"Aucun niveau n'est associé à l'examen {TitreType} — configurez-le dans Paramètres → Académique."
                    : "Choisissez les classes concernées pour constituer la liste des candidats.";
                return;
            }

            var candidats = await _service.ObtenirCandidatsAsync(Session.Id, ct);
            var eleves = _elevesParId();
            var classes = _classesParId();

            var lignes = new List<CandidatExamenLigne>();
            foreach (var candidat in candidats.OrderBy(c => c.ClasseId))
            {
                if (!eleves.TryGetValue(candidat.EleveId, out var eleve)) continue;
                var nomClasse = classes.TryGetValue(candidat.ClasseId, out var classe) ? classe.Nom : "—";
                lignes.Add(new CandidatExamenLigne(
                    candidat.Id, Session.Id, candidat.EleveId, candidat.ClasseId,
                    $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom), eleve.MatriculeAffiche, nomClasse, candidat.Resultat));
            }
            _candidatsTous = lignes;
            OnPropertyChanged(nameof(Candidats));

            var classesConcernees = _candidatsTous.Select(c => c.Classe).Distinct().OrderBy(c => c, StringComparer.Ordinal);
            Titre = $"Session {TitreType} {AnneeLibelle}";
            SousTitre = _candidatsTous.Count switch
            {
                0 => "Aucun candidat.",
                1 => $"1 candidat · {string.Join(", ", classesConcernees)}",
                _ => $"{_candidatsTous.Count} candidats · {string.Join(", ", classesConcernees)}",
            };

            var admis = _candidatsTous.Count(c => c.Resultat == ResultatExamenApi.Admis);
            var ajournes = _candidatsTous.Count(c => c.Resultat == ResultatExamenApi.Ajourne);
            var enAttente = _candidatsTous.Count - admis - ajournes;
            NoteCandidatsRestants = Session.Etape == EtapeSessionExamenApi.ResultatsRecus
                ? $"{admis} admis(e) · {ajournes} ajourné(e)(s)"
                : $"{enAttente} candidat(s) en attente de résultat.";

            TexteRecherche = null;
            FiltreClasse = null;
            OptionResultatSelectionnee = OptionsResultatExamen.Toutes[0];
            FiltreResultat = null;
            PageActuelle = 1;
            RafraichirAffichage();
            OnPropertyChanged(nameof(ClassesDisponiblesFiltre));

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
            OnPropertyChanged(nameof(PeutAnnulerTransmission));
            OnPropertyChanged(nameof(PeutAnnulerConvocation));
            OnPropertyChanged(nameof(PeutAjouterClasse));
            OnPropertyChanged(nameof(ClassesDisponiblesPourAjout));
            ClasseAAjouter = null;

            var candidatsDetectes = await _service.ObtenirCandidatsDetectesAsync(Session.Id, ct);
            NombreCandidatsDetectes = candidatsDetectes.Count;
            OnPropertyChanged(nameof(PeutAjouterCandidatsDetectes));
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

    /// <summary>Recalcule <see cref="CandidatsAffiches"/> (recherche + filtres
    /// + pagination, même convention que PresencesViewModel — TaillePage=20)
    /// à partir de <see cref="Candidats"/>, qui reste seul à jour par
    /// ChargerAsync.</summary>
    private void RafraichirAffichage()
    {
        IEnumerable<CandidatExamenLigne> filtres = _candidatsTous;

        if (!string.IsNullOrWhiteSpace(TexteRecherche))
        {
            var recherche = TexteRecherche.Trim();
            filtres = filtres.Where(c =>
                c.Nom.Contains(recherche, StringComparison.OrdinalIgnoreCase) ||
                c.Matricule.Contains(recherche, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(FiltreClasse))
        {
            filtres = filtres.Where(c => c.Classe == FiltreClasse);
        }

        if (FiltreResultat.HasValue)
        {
            filtres = filtres.Where(c => c.Resultat == FiltreResultat.Value);
        }

        var liste = filtres.ToList();
        NombreDePages = Math.Max(1, (int)Math.Ceiling(liste.Count / (double)TaillePage));
        if (PageActuelle > NombreDePages) { PageActuelle = NombreDePages; return; }
        if (PageActuelle < 1) { PageActuelle = 1; return; }

        var page = liste.Skip((PageActuelle - 1) * TaillePage).Take(TaillePage).ToList();
        CandidatsAffiches.Clear();
        foreach (var ligne in page) CandidatsAffiches.Add(ligne);

        PageSuivanteCommand.NotifyCanExecuteChanged();
        PagePrecedenteCommand.NotifyCanExecuteChanged();
    }

    private bool PeutPagePrecedente => PageActuelle > 1;
    private bool PeutPageSuivante => PageActuelle < NombreDePages;

    [RelayCommand(CanExecute = nameof(PeutPagePrecedente))]
    private void PagePrecedente() => PageActuelle--;

    [RelayCommand(CanExecute = nameof(PeutPageSuivante))]
    private void PageSuivante() => PageActuelle++;

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    /// <summary>"Créer la session" : ouvre la sélection manuelle des classes
    /// (bornées au niveau associé à cet examen, voir ClassesEligibles),
    /// recharge ce panneau si la session a été créée.</summary>
    [RelayCommand]
    private async Task CreerSessionAsync()
    {
        var vm = new NouvelleSessionExamenViewModel(_type, TitreType, AnneeScolaireId, ClassesEligibles, _service);
        var cree = await ServiceModal.Instance.OuvrirAsync(vm);
        if (cree == true)
        {
            MessageConfirmation = $"Session {TitreType} créée.";
            await RechargerAsync();
        }
    }

    /// <summary>Recharge ce panneau seul (même année/classes déjà connues),
    /// après une action qui vient de changer l'étape côté serveur.</summary>
    private async Task RechargerAsync()
    {
        var sessions = await _service.ObtenirSessionsExamenAsync(CancellationToken.None);
        var messagePreserve = MessageConfirmation;
        await ChargerAsync(AnneeScolaireId, AnneeLibelle, ClassesEligibles, sessions, CancellationToken.None);
        MessageConfirmation = messagePreserve;
    }

    /// <summary>Construit le CSV de la liste des candidats — le sélecteur de
    /// fichiers du système (Avalonia.Platform.Storage) reste hors de ce
    /// ViewModel, voir ExamensView.axaml.cs (même séparation que
    /// FinancesViewModel.ConstruireExportCsv). Exporte TOUJOURS l'ensemble
    /// complet des candidats (Candidats), jamais seulement la page affichée.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var builder = new StringBuilder();
        builder.AppendLine("Matricule;Nom;Prenom;Classe");
        foreach (var candidat in _candidatsTous)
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
        MessageConfirmation = null;
        try
        {
            await _service.ExporterListeCandidatsAsync(Session.Id, CancellationToken.None);
            MessageConfirmation = "Liste des candidats exportée et transmise.";
            await RechargerAsync();
        }
        catch (DomainException ex)
        {
            Erreur = $"Impossible d'exporter la liste des candidats : {ex.Message}";
        }
        catch (AppelApiEchoueException ex)
        {
            Erreur = $"Impossible d'exporter la liste des candidats : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            Erreur = $"Impossible d'exporter la liste des candidats : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstEnCoursAction = false;
        }
    }

    /// <summary>La modale générique de confirmation (ConfirmationViewModel)
    /// catche déjà tout ce qu'elle reçoit (AppelApiEchoueException et un
    /// filet générique pour le reste, dont DomainException) et affiche son
    /// propre message d'erreur SANS se fermer — ConfirmerAsync ne retourne
    /// donc jamais d'échec distinguable ici, seulement true (réussi) ou
    /// false (annulé par l'utilisateur) ; aucun catch supplémentaire n'est
    /// donc nécessaire autour de cet appel.</summary>
    [RelayCommand]
    private async Task ConvoquerAsync()
    {
        if (Session is null) return;

        EstEnCoursAction = true;
        try
        {
            var confirme = await ServiceModal.Instance.ConfirmerAsync(
                "Marquer les candidats convoqués ?",
                $"Les {_candidatsTous.Count} candidats de « {Titre} » seront marqués convoqués.",
                ct => _service.MarquerCandidatsConvoquesAsync(Session.Id, ct),
                texteConfirmer: "Marquer convoqués");

            if (confirme)
            {
                MessageConfirmation = "Candidats marqués convoqués.";
                await RechargerAsync();
            }
        }
        finally
        {
            EstEnCoursAction = false;
        }
    }

    /// <summary>Enregistre le résultat d'un candidat puis recharge ce
    /// panneau — un rechargement complet (pas une simple mise à jour locale)
    /// est nécessaire pour refléter le passage automatique à l'étape
    /// "Résultats reçus" dès que le dernier candidat est traité (règle
    /// portée par EnregistrerResultatCandidatHandler, côté serveur).</summary>
    public async Task DefinirResultatAsync(CandidatExamenLigne ligne, ResultatExamenApi resultat)
    {
        if (Session is null || EstEnCoursAction) return;

        EstEnCoursAction = true;
        Erreur = null;
        MessageConfirmation = null;
        try
        {
            await _service.EnregistrerResultatCandidatAsync(Session.Id, ligne.Id, resultat, CancellationToken.None);
            MessageConfirmation = resultat == ResultatExamenApi.Admis
                ? $"{ligne.Nom} marqué(e) admis(e)."
                : $"{ligne.Nom} marqué(e) ajourné(e).";
            await RechargerAsync();
        }
        catch (DomainException ex)
        {
            Erreur = $"Impossible d'enregistrer ce résultat : {ex.Message}";
        }
        catch (AppelApiEchoueException ex)
        {
            Erreur = $"Impossible d'enregistrer ce résultat : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            Erreur = $"Impossible d'enregistrer ce résultat : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstEnCoursAction = false;
        }
    }

    /// <summary>Point 12.1 de l'audit (retour en arrière) — même patron de confirmation
    /// (destructif) que <see cref="ConvoquerAsync"/> : la modale générique catche déjà tout
    /// ce qu'elle reçoit, aucun catch supplémentaire n'est nécessaire ici.</summary>
    [RelayCommand]
    private async Task AnnulerTransmissionAsync()
    {
        if (Session is null) return;

        EstEnCoursAction = true;
        try
        {
            var confirme = await ServiceModal.Instance.ConfirmerAsync(
                "Annuler la transmission ?",
                $"« {Titre} » redeviendra une liste de candidats à constituer — vous pourrez de nouveau ajouter des classes.",
                ct => _service.AnnulerTransmissionAsync(Session.Id, ct),
                texteConfirmer: "Annuler la transmission", destructif: true);

            if (confirme)
            {
                MessageConfirmation = "Transmission annulée.";
                await RechargerAsync();
            }
        }
        finally
        {
            EstEnCoursAction = false;
        }
    }

    /// <summary>Point 12.1 de l'audit (retour en arrière) — même patron que
    /// <see cref="AnnulerTransmissionAsync"/>.</summary>
    [RelayCommand]
    private async Task AnnulerConvocationAsync()
    {
        if (Session is null) return;

        EstEnCoursAction = true;
        try
        {
            var confirme = await ServiceModal.Instance.ConfirmerAsync(
                "Annuler la convocation ?",
                $"« {Titre} » redeviendra une liste transmise mais pas encore convoquée.",
                ct => _service.AnnulerConvocationAsync(Session.Id, ct),
                texteConfirmer: "Annuler la convocation", destructif: true);

            if (confirme)
            {
                MessageConfirmation = "Convocation annulée.";
                await RechargerAsync();
            }
        }
        finally
        {
            EstEnCoursAction = false;
        }
    }

    /// <summary>Point 12.2 de l'audit (ajout de classe après création) — même patron
    /// try/catch que <see cref="ConfirmerExportAsync"/> (une addition n'est pas destructive,
    /// pas de modale de confirmation).</summary>
    [RelayCommand]
    private async Task AjouterClasseAsync()
    {
        if (Session is null || ClasseAAjouter is not { } classe) return;

        EstEnCoursAction = true;
        Erreur = null;
        MessageConfirmation = null;
        try
        {
            var nombreAjoutes = await _service.AjouterClasseAsync(Session.Id, classe.Id, CancellationToken.None);
            MessageConfirmation = $"{nombreAjoutes} candidat(s) ajouté(s) depuis « {classe.Nom} ».";
            await RechargerAsync();
        }
        catch (DomainException ex)
        {
            Erreur = $"Impossible d'ajouter cette classe : {ex.Message}";
        }
        catch (AppelApiEchoueException ex)
        {
            Erreur = $"Impossible d'ajouter cette classe : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            Erreur = $"Impossible d'ajouter cette classe : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstEnCoursAction = false;
        }
    }

    /// <summary>Point 12.3 de l'audit (détection automatique des inscriptions) — même patron
    /// try/catch que <see cref="AjouterClasseAsync"/>.</summary>
    [RelayCommand]
    private async Task AjouterCandidatsDetectesAsync()
    {
        if (Session is null) return;

        EstEnCoursAction = true;
        Erreur = null;
        MessageConfirmation = null;
        try
        {
            var nombreAjoutes = await _service.AjouterCandidatsDetectesAsync(Session.Id, CancellationToken.None);
            MessageConfirmation = $"{nombreAjoutes} nouveau(x) candidat(s) ajouté(s).";
            await RechargerAsync();
        }
        catch (DomainException ex)
        {
            Erreur = $"Impossible d'ajouter les candidats détectés : {ex.Message}";
        }
        catch (AppelApiEchoueException ex)
        {
            Erreur = $"Impossible d'ajouter les candidats détectés : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            Erreur = $"Impossible d'ajouter les candidats détectés : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstEnCoursAction = false;
        }
    }
}
