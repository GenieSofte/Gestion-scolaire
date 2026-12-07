using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.ImportNotes;

/// <summary>Une case de l'aperçu : corrigeable sur place (revérifiée aussitôt), « Remplacer » pour une note différente (non coché par défaut).</summary>
public sealed partial class CelluleApercu : ObservableObject
{
    private readonly Action _changee;

    public CelluleApercu(CelluleNotes cellule, Action changee)
    {
        _changee = changee;
        Cellule = cellule;
        Brut = cellule.Brut;
    }

    public CelluleNotes Cellule { get; private set; }
    public string Libelle => $"{Cellule.Eleve} · {Cellule.Evaluation}" + (Cellule.Feuille.Length > 0 ? $" ({Cellule.Feuille})" : "");
    public bool EstNouvelle => Cellule.Statut == StatutCelluleNotes.Nouvelle;
    public bool EstIdentique => Cellule.Statut == StatutCelluleNotes.Identique;
    public bool EstDifferente => Cellule.Statut == StatutCelluleNotes.Differente;
    public bool EstErreur => Cellule.Statut == StatutCelluleNotes.Erreur;
    public bool EstIgnoree => Cellule.Statut == StatutCelluleNotes.Ignoree;
    public bool AAction => EstDifferente || EstErreur || EstIgnoree;
    public string TexteStatut => Cellule.Statut switch
    {
        StatutCelluleNotes.Nouvelle => "Nouvelle note",
        StatutCelluleNotes.Identique => "Identique",
        StatutCelluleNotes.Differente => $"{Cellule.TexteAncienne} → {Cellule.TexteNouvelle}",
        StatutCelluleNotes.Erreur => "À corriger",
        _ => "Ignorée",
    };
    public string? Message => Cellule.Message ?? (EstDifferente ? (Remplacer ? "La nouvelle note remplacera l'ancienne." : $"On garde {Cellule.TexteAncienne}.") : null);

    /// <summary>Sera écrite : nouvelle, ou différente et « Remplacer » coché.</summary>
    public bool SeraEcrite => EstNouvelle || (EstDifferente && Remplacer);

    [ObservableProperty, NotifyPropertyChangedFor(nameof(SeraEcrite), nameof(Message))] public partial bool Remplacer { get; set; }
    partial void OnRemplacerChanged(bool value) => _changee();

    [ObservableProperty] public partial string Brut { get; set; } = "";
    partial void OnBrutChanged(string value)
    {
        if (value == Cellule.Brut) return;
        var (statut, valeur, absent, message) = ControleImportNotes.Evaluer(value, Cellule.Bareme, Cellule.Ancienne);
        Cellule = Cellule with { Brut = value.Trim(), Statut = statut, Valeur = valeur, Absent = absent, Message = message };
        foreach (var p in new[] { nameof(Cellule), nameof(EstNouvelle), nameof(EstIdentique), nameof(EstDifferente), nameof(EstErreur), nameof(EstIgnoree),
                     nameof(TexteStatut), nameof(Message), nameof(SeraEcrite) })
            OnPropertyChanged(p);
        _changee();
    }
}

/// <summary>Travail 20 : « Importer des notes » en 3 étapes (Modèle, Vérification, Terminé), ouvert depuis la saisie des notes avec sa classe,
/// sa période et sa matière. Rien n'est écrit avant « Enregistrer » ; l'écriture est une seule transaction (<see cref="ServiceImportNotesLocal"/>).</summary>
public sealed partial class ImporterNotesViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _classeId, _periodeId, _matiereId;
    private readonly string _classe, _periode, _matiere;
    private byte[]? _cle;
    private EnteteImportNotes? _entete;
    private string _nomFichier = "", _empreinte = "";
    private Guid? _importId;
    private bool _importe;

    public ImporterNotesViewModel(Guid classeId, string classe, Guid periodeId, string periode, Guid matiereId, string matiere, bool peutToutesMatieres)
    {
        (_classeId, _classe, _periodeId, _periode, _matiereId, _matiere) = (classeId, classe, periodeId, periode, matiereId, matiere);
        PeutToutesMatieres = peutToutesMatieres;
        Chargement = ChargerAsync();
    }

    public Task Chargement { get; }
    public bool PeutToutesMatieres { get; }
    public string TexteContexte => $"{_classe} · {_periode} · {(ToutesMatieres ? "toutes les matières" : _matiere)}";

    public ObservableCollection<CelluleApercu> Cellules { get; } = [];
    public ObservableCollection<CelluleApercu> CellulesVisibles { get; } = [];
    public ObservableCollection<string> Ecartes { get; } = [];

    [ObservableProperty, NotifyPropertyChangedFor(nameof(TexteEtape), nameof(EstEtapeModele), nameof(EstEtapeVerification), nameof(EstEtapeTermine))]
    public partial int Etape { get; set; } = 1;
    public string TexteEtape => $"Étape {Etape} sur 3 · " + Etape switch { 1 => "Modèle", 2 => "Vérification", _ => "Terminé" };
    public bool EstEtapeModele => Etape == 1;
    public bool EstEtapeVerification => Etape == 2;
    public bool EstEtapeTermine => Etape == 3;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(TexteContexte))] public partial bool ToutesMatieres { get; set; }
    [ObservableProperty] public partial string? Message { get; set; }
    [ObservableProperty] public partial string? MessageSucces { get; set; }
    [ObservableProperty] public partial string? InfoModele { get; set; }
    [ObservableProperty] public partial bool EstOccupe { get; set; }
    [ObservableProperty] public partial bool ToutVoir { get; set; }
    [ObservableProperty] public partial bool PeutAnnulerImport { get; set; }
    [ObservableProperty] public partial bool ConfirmationRemplacement { get; set; }
    [ObservableProperty] public partial string NombreTape { get; set; } = "";

    public int NombreAEcrire => Cellules.Count(c => c.SeraEcrite);
    public int NombreDifferentes => Cellules.Count(c => c.EstDifferente);
    public bool ADifferentes => NombreDifferentes > 0;
    public string TexteCompteurs =>
        $"● {Cellules.Count(c => c.EstNouvelle)} nouvelles   ○ {Cellules.Count(c => c.EstIdentique)} identiques   ▲ {NombreDifferentes} différentes"
        + $"   ✕ {Cellules.Count(c => c.EstErreur)} à corriger" + (Ecartes.Count > 0 ? $"   🔒 {Ecartes.Count} écarté{(Ecartes.Count > 1 ? "s" : "")}" : "");
    public string TexteBoutonEnregistrer => $"Enregistrer {NombreAEcrire} note{(NombreAEcrire > 1 ? "s" : "")}";
    public bool PeutEnregistrer => NombreAEcrire > 0 && !EstOccupe;
    public string TexteConfirmation => $"Tapez {NombreDifferentes} pour remplacer les {NombreDifferentes} notes différentes par celles du fichier :";

    private async Task ChargerAsync()
    {
        try
        {
            _cle = await ServiceImportNotesLocal.CleAsync(CancellationToken.None);
            if (_cle is null) Message = "La clé de sécurité de l'école n'est pas encore sur ce poste : synchronisez, puis rouvrez l'import.";
            await MettreAJourInfoAsync();
        }
        catch (Exception ex) when (ex is DomainException) { Message = ex.Message; }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Message = "Impossible de préparer l'import. Fermez puis rouvrez la fenêtre."; }
    }

    partial void OnToutesMatieresChanged(bool value) => _ = MettreAJourInfoAsync();

    private Task<DonneesImportNotes> ChargerDonneesAsync(IReadOnlyCollection<Guid>? matieres) =>
        ServiceImportNotesLocal.ChargerAsync(_classeId, _periodeId, matieres, CancellationToken.None);

    private async Task MettreAJourInfoAsync()
    {
        DonneesImportNotes d;
        try { d = await ChargerDonneesAsync(ToutesMatieres ? null : [_matiereId]); }
        catch (DomainException ex) { Message = ex.Message; return; }
        var evaluations = d.Matieres.Sum(m => m.Evaluations.Count);
        InfoModele = evaluations == 0
            ? "Aucune évaluation pour l'instant : créez d'abord les évaluations (Devoir 1, Composition…) dans la saisie des notes."
            : $"{d.Eleves.Count} élève{(d.Eleves.Count > 1 ? "s" : "")} · {evaluations} évaluation{(evaluations > 1 ? "s" : "")}"
              + (d.Matieres.Count > 1 ? $" · {d.Matieres.Count} matières, une feuille chacune" : "");
    }

    /// <summary>Le modèle à enregistrer : (nom proposé, contenu), ou null avec un message.</summary>
    public async Task<(string Nom, byte[] Contenu)?> ConstruireModeleAsync()
    {
        Message = null;
        if (_cle is null) { Message = "La clé de sécurité de l'école n'est pas encore sur ce poste : synchronisez, puis réessayez."; return null; }
        try
        {
            var d = await ChargerDonneesAsync(ToutesMatieres ? null : [_matiereId]);
            if (d.Matieres.Count == 0) { Message = "Aucune évaluation : créez d'abord les évaluations dans la saisie des notes."; return null; }
            return (ModeleImportNotes.NomFichier(d), ModeleImportNotes.Construire(d, _cle));
        }
        catch (DomainException ex) { Message = ex.Message; return null; }
    }

    /// <summary>Étape 1 → 2 : lit le fichier rempli, vérifie sa signature et sa classe, le compare aux notes actuelles.</summary>
    public async Task ChargerFichierAsync(string nomFichier, byte[] contenu)
    {
        Message = null;
        EstOccupe = true;
        try
        {
            var classeur = LecteurTableur.LireClasseur(nomFichier, contenu);
            var (entete, erreur) = ControleImportNotes.LireEntete(classeur, _cle);
            if (entete is null) { Message = erreur; return; }
            if (ControleImportNotes.VerifierContexte(entete, _classeId, _classe, _periodeId, _periode) is { } autre) { Message = autre; return; }

            var actuelles = await ChargerDonneesAsync(entete.Feuilles.Select(f => f.MatiereId).ToList());
            var (resultat, erreurComparaison) = ControleImportNotes.Comparer(classeur, entete, actuelles);
            if (resultat is null) { Message = erreurComparaison; return; }

            _entete = entete;
            _nomFichier = System.IO.Path.GetFileName(nomFichier);
            _empreinte = Convert.ToHexString(SHA256.HashData(contenu))[..16];
            Cellules.Clear();
            foreach (var c in resultat.Cellules) Cellules.Add(new CelluleApercu(c, Rafraichir));
            Ecartes.Clear();
            foreach (var e in resultat.Ecartes) Ecartes.Add(e);
            if (Cellules.Count == 0 && Ecartes.Count == 0) { Message = "Le fichier ne contient aucune note : remplissez le modèle puis déposez-le de nouveau."; return; }
            Etape = 2;
            Rafraichir();
        }
        catch (DomainException ex) { Message = ex.Message; }
        finally { EstOccupe = false; }
    }

    partial void OnToutVoirChanged(bool value) => Rafraichir();
    partial void OnEstOccupeChanged(bool value) => OnPropertyChanged(nameof(PeutEnregistrer));

    private void Rafraichir()
    {
        CellulesVisibles.Clear();
        foreach (var c in Cellules.Where(c => ToutVoir || c.AAction).OrderByDescending(c => c.EstErreur).ThenByDescending(c => c.EstDifferente).ThenBy(c => c.Libelle))
            CellulesVisibles.Add(c);
        foreach (var p in new[] { nameof(TexteCompteurs), nameof(TexteBoutonEnregistrer), nameof(PeutEnregistrer), nameof(NombreAEcrire), nameof(NombreDifferentes), nameof(ADifferentes), nameof(TexteConfirmation) })
            OnPropertyChanged(p);
    }

    [RelayCommand] private void DemanderRemplacementTotal() { NombreTape = ""; ConfirmationRemplacement = NombreDifferentes > 0; }
    [RelayCommand] private void AbandonnerRemplacementTotal() => ConfirmationRemplacement = false;

    /// <summary>« Remplacer toutes les différences » : il faut taper le nombre de notes concernées.</summary>
    [RelayCommand]
    private void ConfirmerRemplacementTotal()
    {
        if (NombreTape.Trim() != NombreDifferentes.ToString()) { Message = $"Tapez exactement {NombreDifferentes} pour confirmer."; return; }
        Message = null;
        foreach (var c in Cellules.Where(c => c.EstDifferente)) c.Remplacer = true;
        ConfirmationRemplacement = false;
    }

    [RelayCommand]
    private void Retour()
    {
        Message = null;
        ConfirmationRemplacement = false;
        Etape = 1;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        if (!PeutEnregistrer || _entete is null) return;
        EstOccupe = true;
        Message = null;
        try
        {
            var notes = Cellules.Where(c => c.SeraEcrite)
                .Select(c => new NoteAImporter(c.Cellule.EvaluationId, c.Cellule.EleveId, c.Cellule.Valeur, c.Cellule.Absent, c.Cellule.Ancienne)).ToList();
            var ignorees = Cellules.Count(c => !c.SeraEcrite && !c.EstIdentique);
            var r = await ServiceImportNotesLocal.ImporterAsync(_classeId, _periodeId, notes, _nomFichier, _empreinte, ignorees, CancellationToken.None);
            _importId = r.ImportId;
            _importe = true;
            PeutAnnulerImport = true;
            var total = r.Creees + r.Remplacees;
            MessageSucces = $"{total} note{(total > 1 ? "s" : "")} enregistrée{(total > 1 ? "s" : "")} en {_classe} ({_periode})"
                + (r.Remplacees > 0 ? $", dont {r.Remplacees} remplacée{(r.Remplacees > 1 ? "s" : "")}" : "")
                + (ignorees > 0 ? $" · {ignorees} case{(ignorees > 1 ? "s" : "")} non importée{(ignorees > 1 ? "s" : "")}" : "")
                + ". Les moyennes sont recalculées à l'affichage.";
            Etape = 3;
        }
        catch (Exception ex) when (ex is DomainException) { Message = ex.Message; }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Message = "L'import n'a pas pu être enregistré : aucune note n'a été écrite. Réessayez."; }
        finally { EstOccupe = false; }
    }

    [RelayCommand]
    private async Task AnnulerImportAsync()
    {
        if (_importId is not { } id) return;
        EstOccupe = true;
        Message = null;
        try
        {
            var r = await ServiceImportNotesLocal.AnnulerAsync(id, CancellationToken.None);
            PeutAnnulerImport = false;
            MessageSucces = $"Import annulé : {r.Remises} note{(r.Remises > 1 ? "s" : "")} remise{(r.Remises > 1 ? "s" : "")} à leur valeur d'avant."
                + (r.Gardees.Count == 0 ? "" : $" Gardées : {string.Join(" ; ", r.Gardees)}.");
        }
        catch (Exception ex) when (ex is DomainException) { Message = ex.Message; }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Message = "L'annulation n'a pas pu être enregistrée. Réessayez."; }
        finally { EstOccupe = false; }
    }

    [RelayCommand] private void Fermer() => Fermer(_importe);
}
