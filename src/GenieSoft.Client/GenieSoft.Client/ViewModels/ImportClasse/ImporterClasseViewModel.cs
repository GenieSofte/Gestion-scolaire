using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.ImportClasse;

/// <summary>Choix d'une colonne à l'étape 2.</summary>
public sealed partial class ColonneChoix : ObservableObject
{
    public ColonneChoix(ColonneDetectee colonne) { Colonne = colonne; Champ = colonne.Champ; }
    public ColonneDetectee Colonne { get; }
    public string Entete => Colonne.Entete;
    public string Exemples => Colonne.Exemples.Count == 0 ? "(vide)" : string.Join(" · ", Colonne.Exemples);
    public static IReadOnlyList<OptionChamp> Options { get; } = ColonnesImport.Libelles.Select(p => new OptionChamp(p.Key, p.Value)).ToList();
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Option))] public partial ChampImport Champ { get; set; }
    public OptionChamp Option { get => Options.First(o => o.Champ == Champ); set { if (value is not null) Champ = value.Champ; } }
}

public sealed record OptionChamp(ChampImport Champ, string Libelle)
{
    public override string ToString() => Libelle;
}

/// <summary>Une ligne de l'aperçu (étape 3), corrigeable sur place.</summary>
public sealed partial class LigneApercu : ObservableObject
{
    private readonly Action _recontroler;
    private bool _chargement;

    public LigneApercu(LigneImportClasse ligne, Action recontroler) { _recontroler = recontroler; Appliquer(ligne); }

    public LigneImportClasse Ligne { get; private set; } = null!;
    public int NumeroLigne => Ligne.NumeroLigne;
    public string TexteLigne => $"Ligne {Ligne.NumeroLigne}";
    public bool EstPret => Ligne.Statut == StatutLigneImport.Pret;
    public bool EstAVerifier => Ligne.Statut == StatutLigneImport.AVerifier;
    public bool EstACorriger => Ligne.Statut == StatutLigneImport.ACorriger;
    public string TexteStatut => Ligne.Statut switch { StatutLigneImport.Pret => "Prêt", StatutLigneImport.AVerifier => "À vérifier", _ => "À corriger" };
    public string Raison => Ligne.Raison;
    public bool ACreer { get => Ligne.Decision == DecisionLigneImport.Creer; set { if (!_chargement) { Decision = value ? DecisionLigneImport.Creer : DecisionLigneImport.Ignorer; _recontroler(); } } }
    public DecisionLigneImport? Decision { get; private set; }

    [ObservableProperty] public partial string Nom { get; set; } = "";
    [ObservableProperty] public partial string Prenom { get; set; } = "";
    [ObservableProperty] public partial string Sexe { get; set; } = "";
    [ObservableProperty] public partial string DateNaissance { get; set; } = "";
    [ObservableProperty] public partial string Matricule { get; set; } = "";

    /// <summary>Champs corrigés à la main (ils remplacent la cellule du fichier au prochain contrôle).</summary>
    public Dictionary<ChampImport, string> Corrections { get; } = [];

    public void Appliquer(LigneImportClasse ligne)
    {
        _chargement = true;
        Ligne = ligne;
        Nom = ligne.Nom; Prenom = ligne.Prenom; Matricule = ligne.Matricule;
        Sexe = Corrections.GetValueOrDefault(ChampImport.Sexe) ?? (ligne.Sexe is { } s ? s[..1] : "");
        DateNaissance = Corrections.GetValueOrDefault(ChampImport.DateNaissance) ?? ligne.DateNaissance?.ToString("dd/MM/yyyy") ?? "";
        _chargement = false;
        OnPropertyChanged(string.Empty);
    }

    private void Corriger(ChampImport champ, string valeur) { if (_chargement) return; Corrections[champ] = valeur; _recontroler(); }
    partial void OnNomChanged(string value) => Corriger(ChampImport.Nom, value);
    partial void OnPrenomChanged(string value) => Corriger(ChampImport.Prenom, value);
    partial void OnSexeChanged(string value) => Corriger(ChampImport.Sexe, value);
    partial void OnDateNaissanceChanged(string value) => Corriger(ChampImport.DateNaissance, value);
    partial void OnMatriculeChanged(string value) => Corriger(ChampImport.Matricule, value);
}

/// <summary>Travail 19 : assistant « Importer une classe » en 4 étapes (Fichier, Colonnes, Vérification, Terminé). Rien n'est écrit
/// avant le bouton « Créer N élèves » ; l'écriture est une seule transaction (<see cref="ServiceImportClasseLocal"/>).</summary>
public sealed partial class ImporterClasseViewModel : ModalViewModelBase<bool>
{
    private readonly IClasseRepository _classes;
    private readonly IEleveRepository _eleves;
    private readonly IServiceMatricules? _matricules;
    private IReadOnlyList<string[]> _lignes = [];
    private int _ligneEntete;
    private string _nomFichier = "";
    private string _empreinte = "";
    private IReadOnlyList<EleveExistantImport> _existants = [];
    private bool _matriculeAuto;
    private Guid? _importId;
    private bool _importe;

    public ImporterClasseViewModel(IClasseRepository classes, IEleveRepository eleves, IServiceMatricules? matricules)
    {
        _classes = classes;
        _eleves = eleves;
        _matricules = matricules;
        _ = ChargerAsync();
    }

    public ObservableCollection<ClasseApiDto> Classes { get; } = [];
    public ObservableCollection<ColonneChoix> Colonnes { get; } = [];
    public ObservableCollection<LigneApercu> Lignes { get; } = [];
    public ObservableCollection<LigneApercu> LignesVisibles { get; } = [];

    [ObservableProperty, NotifyPropertyChangedFor(nameof(TexteEtape), nameof(EstEtapeFichier), nameof(EstEtapeColonnes), nameof(EstEtapeVerification), nameof(EstEtapeTermine))]
    public partial int Etape { get; set; } = 1;
    public string TexteEtape => $"Étape {Etape} sur 4 · " + Etape switch { 1 => "Fichier", 2 => "Colonnes", 3 => "Vérification", _ => "Terminé" };
    public bool EstEtapeFichier => Etape == 1;
    public bool EstEtapeColonnes => Etape == 2;
    public bool EstEtapeVerification => Etape == 3;
    public bool EstEtapeTermine => Etape == 4;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(TexteBoutonCreer))] public partial ClasseApiDto? ClasseChoisie { get; set; }
    [ObservableProperty] public partial string? Message { get; set; }
    [ObservableProperty] public partial string? MessageSucces { get; set; }
    [ObservableProperty] public partial bool EstOccupe { get; set; }
    [ObservableProperty] public partial string? NoteColonnes { get; set; }
    [ObservableProperty] public partial bool SansFrais { get; set; }
    [ObservableProperty] public partial bool ToutVoir { get; set; }
    [ObservableProperty] public partial bool PeutAnnulerImport { get; set; }

    public int NombrePrets => Lignes.Count(l => l.Ligne.SeraCree);
    public int NombreAVerifier => Lignes.Count(l => l.EstAVerifier);
    public int NombreACorriger => Lignes.Count(l => l.EstACorriger);
    public string TexteCompteurs => $"● {NombrePrets} à créer   ▲ {NombreAVerifier} à vérifier   ✕ {NombreACorriger} à corriger";
    public string TexteBoutonCreer => $"Créer {NombrePrets} élève{(NombrePrets > 1 ? "s" : "")} dans {ClasseChoisie?.Nom ?? "la classe"}";
    public bool PeutCreer => NombrePrets > 0 && ClasseChoisie is not null && !EstOccupe;
    public bool ALignesNonImportees => Lignes.Any(l => !l.Ligne.SeraCree);

    private async Task ChargerAsync()
    {
        try
        {
            var annee = AnneeActive.Selectionnee?.Id;
            foreach (var c in (await _classes.ObtenirClassesAsync(CancellationToken.None))
                         .Where(c => !c.EstSupprime && (annee is null || c.AnneeScolaireId == annee)).OrderBy(c => c.Nom))
                Classes.Add(c);
            _existants = (await _eleves.ObtenirElevesAsync(CancellationToken.None))
                .Select(e => new EleveExistantImport(e.NumeroMatricule ?? "", e.Nom, e.Prenom, e.DateNaissance)).ToList();
            _matriculeAuto = _matricules is not null && (await _matricules.ObtenirEtatAsync(CancellationToken.None)).Automatique;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Message = "Impossible de charger les classes et les élèves. Fermez puis rouvrez l'import.";
        }
    }

    public byte[] ConstruireModele() => ModeleImportClasse.Construire();

    /// <summary>Étape 1 : lit le fichier choisi et passe aux colonnes (ou directement à la vérification si tout est reconnu).</summary>
    public void ChargerFichier(string nomFichier, byte[] contenu)
    {
        Message = null;
        if (ClasseChoisie is null) { Message = "Choisissez d'abord la classe de destination."; return; }
        var lu = LecteurTableur.Lire(nomFichier, contenu);
        if (lu.Erreur is not null) { Message = lu.Erreur; return; }
        var entete = ColonnesImport.TrouverEntete(lu.Lignes);
        if (entete < 0) { Message = "Aucune ligne d'en-tête reconnue (Nom, Prénom, Sexe…) dans les 10 premières lignes. Utilisez le modèle."; return; }
        if (lu.Lignes.Count <= entete + 1) { Message = "Ce fichier ne contient aucun élève sous l'en-tête."; return; }

        _lignes = lu.Lignes;
        _ligneEntete = entete;
        _nomFichier = System.IO.Path.GetFileName(nomFichier);
        _empreinte = Convert.ToHexString(SHA256.HashData(contenu))[..16];
        var colonnes = ColonnesImport.Detecter(_lignes, entete);
        Colonnes.Clear();
        foreach (var c in colonnes) Colonnes.Add(new ColonneChoix(c));
        Lignes.Clear();
        if (ColonnesImport.ToutReconnu(colonnes))
        {
            NoteColonnes = "Toutes les colonnes ont été reconnues : l'étape Colonnes a été passée.";
            Verifier();
        }
        else Etape = 2;
    }

    [RelayCommand]
    private void ValiderColonnes()
    {
        var champs = Colonnes.Where(c => c.Champ != ChampImport.Ignorer).GroupBy(c => c.Champ).ToList();
        if (champs.FirstOrDefault(g => g.Count() > 1) is { } double_)
        { Message = $"« {ColonnesImport.Libelles[double_.Key]} » est choisi pour deux colonnes : gardez-en une seule."; return; }
        var choisis = champs.Select(g => g.Key).ToHashSet();
        if (!choisis.Contains(ChampImport.NomComplet) && !(choisis.Contains(ChampImport.Nom) && choisis.Contains(ChampImport.Prenom)))
        { Message = "Indiquez la colonne du nom et celle du prénom (ou une colonne « Nom et prénom »)."; return; }
        Message = null;
        NoteColonnes = null;
        Verifier();
    }

    private IReadOnlyList<ColonneDetectee> ColonnesChoisies() => Colonnes.Select(c => c.Colonne with { Champ = c.Champ }).ToList();

    private void Verifier()
    {
        var resultat = ControleImportClasse.Controler(_lignes, _ligneEntete, ColonnesChoisies(), _existants, _matriculeAuto, DateTime.Today);
        Lignes.Clear();
        foreach (var l in resultat) Lignes.Add(new LigneApercu(l, Recontroler));
        Etape = 3;
        Rafraichir();
    }

    /// <summary>Après une correction ou un choix : recontrôle tout le fichier (les doublons dépendent des autres lignes).</summary>
    private void Recontroler()
    {
        var parNumero = Lignes.ToDictionary(l => l.NumeroLigne);
        var decisions = Lignes.Where(l => l.Decision is not null).ToDictionary(l => l.NumeroLigne, l => l.Decision!.Value);
        var resultat = ControleImportClasse.Controler(_lignes, _ligneEntete, ColonnesChoisies(), _existants, _matriculeAuto, DateTime.Today,
            (n, champ) => parNumero.TryGetValue(n, out var l) && l.Corrections.TryGetValue(champ, out var v) ? v : null, decisions);
        foreach (var l in resultat) parNumero[l.NumeroLigne].Appliquer(l);
        Rafraichir();
    }

    partial void OnToutVoirChanged(bool value) => Rafraichir();
    partial void OnEstOccupeChanged(bool value) => OnPropertyChanged(nameof(PeutCreer));

    private void Rafraichir()
    {
        LignesVisibles.Clear();
        foreach (var l in Lignes.Where(l => ToutVoir || !l.EstPret).OrderByDescending(l => l.EstACorriger).ThenByDescending(l => l.EstAVerifier).ThenBy(l => l.NumeroLigne))
            LignesVisibles.Add(l);
        OnPropertyChanged(nameof(TexteCompteurs));
        OnPropertyChanged(nameof(TexteBoutonCreer));
        OnPropertyChanged(nameof(PeutCreer));
        OnPropertyChanged(nameof(NombrePrets));
    }

    [RelayCommand]
    private void Retour()
    {
        Message = null;
        Etape = Etape == 3 && NoteColonnes is null ? 2 : 1;
    }

    [RelayCommand]
    private async Task CreerAsync()
    {
        if (!PeutCreer) return;
        EstOccupe = true;
        Message = null;
        try
        {
            var r = await ServiceImportClasseLocal.ImporterAsync(ClasseChoisie!.Id, Lignes.Select(l => l.Ligne).ToList(), SansFrais, false, _nomFichier, _empreinte, CancellationToken.None);
            _importId = r.ImportId;
            _importe = true;
            PeutAnnulerImport = true;
            MessageSucces = $"{r.Crees} élève{(r.Crees > 1 ? "s" : "")} ajouté{(r.Crees > 1 ? "s" : "")} à {ClasseChoisie.Nom}"
                + (SansFrais ? " · aucun frais appliqué" : $" · frais appliqués : {r.MontantFrais:N0} FCFA").Replace(' ', ' ')
                + (r.Parents > 0 ? $" · {r.Parents} parent{(r.Parents > 1 ? "s" : "")} enregistré{(r.Parents > 1 ? "s" : "")}" : "");
            Etape = 4;
        }
        catch (Exception ex) when (ex is DomainException)
        {
            Message = ex.Message;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Message = "L'import n'a pas pu être enregistré : aucun élève n'a été créé. Réessayez.";
        }
        finally { EstOccupe = false; }
    }

    [RelayCommand]
    private async Task AnnulerImportAsync()
    {
        if (_importId is not { } id) return;
        EstOccupe = true;
        try
        {
            var r = await ServiceImportClasseLocal.AnnulerAsync(id, CancellationToken.None);
            PeutAnnulerImport = false;
            MessageSucces = $"Import annulé : {r.Annules} élève{(r.Annules > 1 ? "s" : "")} retiré{(r.Annules > 1 ? "s" : "")}."
                + (r.Bloques.Count == 0 ? "" : $" Gardés : {string.Join(" ; ", r.Bloques)}.");
        }
        catch (Exception ex) when (ex is DomainException) { Message = ex.Message; }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Message = "L'annulation n'a pas pu être enregistrée. Réessayez."; }
        finally { EstOccupe = false; }
    }

    /// <summary>Lignes non importées : les cellules d'origine + une colonne « Raison », à corriger puis réimporter telles quelles.</summary>
    public byte[] ConstruireLignesNonImportees()
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(';', _lignes[_ligneEntete].Select(ChampCsv.Ecrire).Append("Raison")));
        foreach (var l in Lignes.Where(l => !l.Ligne.SeraCree))
            sb.AppendLine(string.Join(';', l.Ligne.Cellules.Select(ChampCsv.Ecrire).Append(ChampCsv.Ecrire(l.Raison.Length > 0 ? l.Raison : "Ignorée"))));
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(sb.ToString())];
    }

    [RelayCommand] private void Fermer() => Fermer(_importe);
}
